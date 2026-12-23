using Godot;
using System;
using System.Collections.Generic;

/// <summary>Local arena mixer. Every sound is baked once at startup.</summary>
public partial class ArenaAudio : Node
{
    private enum Group { Fight, Cash, Bell }
    private sealed record Cue(AudioStreamWav Sample, Group Group, ulong GapMs, float Detune);
    private readonly Dictionary<string, Cue> cues = new();
    private readonly Dictionary<string, ulong> readyAt = new();
    private readonly AudioStreamPlayer[] voices = new AudioStreamPlayer[8];
    private readonly Random variation = new(274);
    private AudioStreamPlayer bed = null!;
    private AudioStreamWav room = null!;
    private bool muted;

    public bool Muted
    {
        get => muted;
        set
        {
            if (muted == value) return;
            muted = value;
            if (bed == null) return;
            if (value) StopAll();
            else StartBed();
        }
    }

    public override void _Ready()
    {
        if (AudioServer.GetDriverName() == "Dummy") return;
        BakeSounds();
        for (int i = 0; i < voices.Length; i++)
        {
            voices[i] = new AudioStreamPlayer();
            AddChild(voices[i]);
        }
        room = Vault().Render(.055f, true);
        bed = new AudioStreamPlayer { Stream = room, VolumeDb = -2 };
        AddChild(bed);
        // Let a parent that starts muted opt out before any playback gets queued.
        Callable.From(StartBed).CallDeferred();
    }

    private void StartBed()
    {
        if (!muted && bed != null && IsInsideTree() && !bed.Playing) bed.Play();
    }

    private void StopAll()
    {
        bed.Stop();
        foreach (var player in voices) player.Stop();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest && bed != null) StopAll();
    }

    public override void _ExitTree()
    {
        if (bed == null) return;
        StopAll();
        bed.Stream = null;
        foreach (var player in voices) player.Stream = null;
        room.Dispose();
        foreach (var sound in cues.Values) sound.Sample.Dispose();
        cues.Clear();
        readyAt.Clear();
        bed = null!;
    }

    public void Play(string cue, float pitch = 1f)
    {
        if (cue == "step") cue = "footsteps";
        if (!cues.TryGetValue(cue, out var sound)) return;
        if (cue is "shop" or "desk") bed.VolumeDb = 0;
        if (cue is "select" or "start") bed.VolumeDb = -2;
        if (cue is "win" or "lose") bed.VolumeDb = -6;
        if (muted) return;
        ulong now = Time.GetTicksMsec();
        if (readyAt.GetValueOrDefault(cue) > now) return;

        // Keep two voices free for transitions even during accelerated combat.
        (int first, int end) = sound.Group switch
        {
            Group.Fight => (0, 3), Group.Cash => (3, 6), _ => (6, 8)
        };
        int slot = first;
        while (slot < end && voices[slot].Playing) slot++;
        if (slot == end)
        {
            if (sound.Group == Group.Fight || cue is "gold" or "drop" or "crowd" or "footsteps") return;
            slot = first;
            for (int i = first + 1; i < end; i++)
                if (voices[i].GetPlaybackPosition() > voices[slot].GetPlaybackPosition()) slot = i;
        }
        readyAt[cue] = now + sound.GapMs;
        var v = voices[slot];
        v.Stream = sound.Sample;
        float drift = 1 + (variation.NextSingle() * 2 - 1) * sound.Detune;
        v.PitchScale = Math.Clamp(pitch * drift, .6f, 1.7f);
        v.Play();
    }

    private void Put(string key, Group group, ulong cooldown, Wave wave, float detune = 0, float gain = 1)
    {
        // Peak-normalize each group so even coincident impulses fit under full scale.
        float peak = group switch { Group.Fight => .074f, Group.Cash => .116f, _ => .174f };
        cues[key] = new Cue(wave.Render(peak * gain), group, cooldown, detune);
    }

    private void BakeSounds()
    {
        Put("select", Group.Cash, 35, new Wave(.22f)
            .Click(0).Link(.012f, 830, .36f).Click(.039f, .62f)
            .Tone(.04f, 198, .024f, .45f, 118, .04f), .015f);
        Put("remove", Group.Cash, 35, new Wave(.21f)
            .Noise(0, .035f, 700, 2000, .67f).Tone(.008f, 420, .026f, .45f, 139, .075f)
            .Click(.073f, .55f), .045f);
        Put("start", Group.Bell, 300, new Wave(2.27f)
            .Click(0).Thud(.017f).Link(.071f, 571, .43f).Thud(.16f)
            .Brass(.16f, 151).Tone(.16f, 76, .49f, .62f, 66, .76f)
            .Tone(.17f, 218, .67f, .28f).VaultEcho());
        Put("hit", Group.Fight, 75, new Wave(.16f)
            .Noise(0, .011f, 1400, 5800, 1).Thud(.003f)
            .Tone(.006f, 1580, .021f, .18f).Tone(.006f, 2380, .012f, .24f), .19f);
        Put("skill", Group.Fight, 140, new Wave(.43f)
            .Noise(0, .088f, 470, 4800, 1, .052f)
            .Tone(0, 170, .067f, .37f, 860, .13f, .034f)
            .Tone(.04f, 350, .07f, .15f, 1750, .11f, .035f)
            .Thud(.126f).Echo(.071f, .27f), .12f);
        Put("edge", Group.Fight, 140, new Wave(.48f)
            .Noise(.01f,.082f,1850,6100,.88f,.076f).Noise(.094f,.057f,100,610,.61f,.039f)
            .Link(.119f,1180,.58f).Tone(.018f,165,.072f,.54f,645,.12f,.06f).Echo(.102f,.23f),.07f);
        Put("venom",Group.Fight,175,new Wave(.51f)
            .Noise(0,.125f,480,4100,.51f,.045f).Tone(0,143,.06f,.7f,323,.07f)
            .Tone(.092f,182,.035f,.54f,559,.05f).Tone(.182f,83,.067f,.75f,259,.12f),.06f);
        Put("rend",Group.Fight,135,new Wave(.41f)
            .Thud(0).Noise(.002f,.079f,95,735,1).Noise(.054f,.054f,1000,4100,.72f)
            .Tone(.019f,342,.064f,.54f,77,.085f).Thud(.108f),.075f);
        Put("frost",Group.Fight,210,new Wave(.82f)
            .Link(0,693,.56f).Link(.041f,1397,.54f).Link(.091f,2070,.53f)
            .Noise(.073f,.111f,2400,7000,.48f,.022f).Click(.164f).Echo(.142f,.31f),.032f);
        Put("scorch",Group.Fight,170,new Wave(.66f)
            .Noise(.002f,.115f,97,820,1,.08f).Noise(.073f,.13f,1100,3200,.56f,.042f)
            .Tone(.027f,96,.22f,.33f,63,.31f).Thud(.111f).Click(.19f).Click(.26f),.125f);
        Put("shock",Group.Fight,155,new Wave(.51f)
            .Click(0).Noise(0,.03f,810,6200,.79f).Tone(.004f,921,.061f,.41f,58,.087f)
            .Noise(.097f,.061f,210,1810,.95f).Thud(.104f).Echo(.069f,.18f),.067f);
        Put("awakening",Group.Fight,360,new Wave(1.1f)
            .Thud(0).Brass(.015f,207).Link(.028f,421,.41f).Link(.096f,630,.39f)
            .Tone(.051f,101,.36f,.51f,159,.24f,.049f).Echo(.154f,.31f),.022f);
        Put("parry", Group.Fight, 100, new Wave(.39f)
            .Click(0).Tone(.003f, 1220, .065f, .70f)
            .Tone(.003f, 1837, .044f, .45f).Tone(.004f, 2770, .047f, .28f)
            .Tone(.008f, 3650, .022f, .35f).Echo(.049f, .15f), .075f);
        Put("dodge", Group.Fight, 100, new Wave(.25f)
            .Noise(0, .042f, 300, 2400, 1, .056f)
            .Tone(.01f, 880, .038f, .11f, 240, .14f, .056f), .13f);
        Put("kill", Group.Fight, 160, new Wave(.55f)
            .Thud(0).Noise(.01f, .047f, 110, 1100, 1)
            .Tone(.044f, 175, .12f, .8f, 56, .26f).Echo(.079f, .22f), .07f);
        Put("tally", Group.Cash, 53, new Wave(.095f)
            .Click(0,.6f).Tone(.003f,968,.035f,.32f,1466,.1f),.02f,.46f);
        Put("gold", Group.Cash, 63, new Wave(.29f)
            .Click(0).Link(.004f, 1165, .56f).Link(.042f, 1554, .70f));
        Put("combo", Group.Cash, 100, new Wave(.63f)
            .Click(0).Link(.009f, 934, .83f).Click(.059f, .65f).Link(.111f, 1399, .63f)
            .Click(.163f, .47f).Brass(.168f, 698).Echo(.086f, .16f));
        Put("drop", Group.Cash, 60, new Wave(.20f)
            .Click(0).Tone(.003f, 2220, .018f, .43f)
            .Click(.053f, .46f).Click(.086f, .23f), .17f, .61f);
        Put("throw", Group.Cash, 95, new Wave(.35f)
            .Click(0).Noise(.005f, .074f, 450, 3200, 1, .050f)
            .Tone(.015f, 345, .08f, .23f, 1300, .25f, .02f), .065f);
        Put("buy", Group.Cash, 60, new Wave(.48f)
            .Click(0).Link(.045f, 995, .6f).Link(.082f, 1163, .38f)
            .Thud(.17f).Click(.17f).Link(.19f, 575, .47f));
        Put("repay", Group.Bell, 240, new Wave(1.44f)
            .Thud(0).Link(.045f, 1067, .36f).Link(.108f, 1347, .54f)
            .Noise(.12f, .12f, 140, 1180, .5f, .14f).Thud(.39f).Click(.39f)
            .Brass(.398f, 232).Tone(.4f, 115, .20f, .59f, 47, .35f).VaultEcho());
        Put("win", Group.Bell, 800, new Wave(2.9f)
            .Thud(0).Brass(.01f, 147).Noise(.15f, .50f, 100, 620, 1, .33f)
            .Link(.46f, 730, .85f).Link(.54f, 691, .51f).Click(.63f)
            .Tone(.49f, 73, .82f, .55f, 71, 1).Tone(.54f, 220, .58f, .29f)
            .Tone(.64f, 294, .52f, .31f).VaultEcho());
        Put("lose", Group.Bell, 800, new Wave(3.12f)
            .Thud(0).Brass(.012f, 113).Tone(.02f, 152, .36f, .43f, 69, .91f)
            .Thud(.49f).Noise(.5f, .26f, 38, 520, 1.1f)
            .Tone(.5f, 91, .8f, .76f, 39, 1.75f)
            .Tone(.54f, 181, .7f, .51f, 73, 1.95f).VaultEcho());
        Put("shop", Group.Bell, 230, new Wave(1.87f)
            .Noise(0, .24f, 45, 845, .99f, .12f).Click(.12f).Thud(.14f)
            .Tone(.14f, 138, .49f, .49f, 81, 1.1f)
            .Tone(.16f, 145, .51f, .39f, 78, 1.2f).VaultEcho(), gain: .76f);
        Put("crowd", Group.Bell, 1150, Crowd(), .03f, .61f);

        // A walking cue is a single heel, sole and stone scrape. The caller owns cadence.
        Put("footsteps", Group.Fight, 155, new Wave(.56f)
            .Noise(0, .021f, 110, 1290, 1).Thud(0)
            .Noise(.046f, .042f, 650, 3200, .37f, .012f)
            .Tone(.061f, 173, .035f, .32f, 93, .067f)
            .Noise(.082f, .034f, 120, 510, .74f).VaultEcho(), .13f, .86f);
        Put("gate", Group.Bell, 650, new Wave(2.38f)
            .Thud(0).Click(.05f).Link(.077f, 584, .68f).Link(.18f, 457, .37f)
            .Noise(.17f, .43f, 80, 900, 1.15f, .13f)
            .Tone(.17f, 130, .45f, .47f, 69, .92f, .078f)
            .Tone(.26f, 404, .41f, .14f, 569, .71f, .15f)
            .Tone(.38f, 426, .35f, .11f, 563, .54f, .11f)
            .Thud(.94f).Brass(.947f, 117).Link(.99f, 458, .31f).VaultEcho());
        Put("desk", Group.Cash, 190, new Wave(.68f)
            .Noise(0, .065f, 780, 2690, .42f, .06f).Thud(.11f)
            .Tone(.11f, 287, .046f, .51f).Click(.114f, .76f)
            .Tone(.12f, 192, .083f, .31f).Echo(.086f, .18f), .045f);
        Put("metal", Group.Cash, 136, new Wave(.79f)
            .Click(0).Link(.017f, 440, .68f).Brass(.02f, 301)
            .Link(.085f, 433, .33f).VaultEcho(), .12f);
        // Thrown goods meeting stone, bodies and each other.
        Put("glass", Group.Cash, 70, new Wave(.55f)
            .Click(0).Noise(0, .022f, 2600, 7600, 1).Link(.004f, 3150, .62f).Link(.021f, 4260, .5f).Link(.047f, 2710, .44f)
            .Noise(.03f, .06f, 3400, 8200, .5f).Click(.105f, .5f).Link(.12f, 3820, .3f).Link(.18f, 4630, .22f).Click(.23f, .3f).Echo(.071f, .16f), .06f, 1.05f);
        Put("clink", Group.Cash, 70, new Wave(.26f)
            .Click(0).Tone(.002f, 2380, .05f, .62f).Tone(.002f, 3610, .03f, .34f).Tone(.004f, 690, .02f, .4f), .06f, .8f);
        Put("clay", Group.Cash, 70, new Wave(.42f)
            .Thud(0).Noise(0, .035f, 340, 2300, 1).Tone(.003f, 610, .025f, .5f, 430, .05f).Click(.045f, .7f)
            .Noise(.06f, .04f, 500, 2600, .5f).Click(.12f, .45f).Click(.17f, .3f), .07f);
        Put("stick", Group.Cash, 70, new Wave(.62f)
            .Click(0).Thud(0).Noise(0, .018f, 900, 5200, 1).Tone(.006f, 214, .16f, .55f, 196, .4f)
            .Tone(.006f, 431, .11f, .34f, 402, .3f).Tone(.008f, 1290, .04f, .3f), .05f);
        Put("flop", Group.Cash, 70, new Wave(.3f)
            .Noise(0, .05f, 70, 620, 1).Thud(.004f).Noise(.055f, .05f, 160, 900, .4f), .08f);
        Put("ping", Group.Cash, 70, new Wave(.5f)
            .Click(0).Link(.002f, 1730, .7f).Tone(.002f, 2590, .11f, .42f).Tone(.003f, 3940, .05f, .22f).Echo(.06f, .14f), .05f, .85f);
        Put("paper", Group.Cash, 90, new Wave(.34f)
            .Noise(0, .03f, 1700, 6400, .9f, .008f).Noise(.07f, .05f, 1300, 5200, .55f, .02f).Noise(.15f, .04f, 900, 3600, .35f, .02f), .08f, .8f);
        Put("burst", Group.Cash, 120, new Wave(.95f)
            .Thud(0).Noise(0, .05f, 300, 5200, 1).Noise(.01f, .2f, 40, 520, 1.1f, .01f)
            .Tone(.004f, 92, .16f, .9f, 41, .34f).Noise(.09f, .26f, 500, 2600, .35f, .05f).Echo(.12f, .22f), .05f);
        Put("keys", Group.Cash, 129, new Wave(.73f)
            .Link(0, 1411, .55f).Link(.027f, 1101, .82f).Link(.074f, 1759, .54f)
            .Link(.124f, 1357, .62f).Link(.19f, 1259, .31f).VaultEcho(), .08f, .69f);
    }

    private static Wave Vault()
    {
        // Slightly detuned machinery, intermittent drafts through the grate, hanging chains.
        var wave = new Wave(23)
            .Noise(0, 120, 30, 180, .75f, .72f)
            .Noise(0, 90, 130, 430, .17f, 1.1f)
            .Tone(0, 52, 80, .095f, 51.68f, 22, .86f)
            .Tone(0, 52.38f, 65, .069f, 52.05f, 19, 1.45f)
            .Tone(0, 103.83f, 73, .051f, 104.34f, 21, 1.6f)
            .Tone(0, 78.12f, 45, .036f, 77.85f, 16, 2)
            .Tone(4, 157, 2.26f, .027f, 165, 5.8f, 1.7f)
            .Tone(13.7f, 111, 1.92f, .042f, 106, 4.8f, .85f);
        var rng = new Random(812);
        for (float t = .4f; t < 22; t += 2 + rng.NextSingle() * 4)
        {
            float draft = .91f + rng.NextSingle();
            float pitch = 276 + 210 * rng.NextSingle();
            wave.Noise(t, 1.09f, 210, 790, .27f, draft)
                .Noise(t + .19f, .74f, 870, 2690, .048f, draft)
                .Tone(t, pitch, .87f, .011f, pitch * .83f, 3.2f, draft);
        }
        foreach (float t in new[] { 4.1f, 12.8f, 18.2f })
        {
            float hz = 530 + rng.NextSingle() * 400;
            wave.Link(t, hz, .057f).Link(t + .072f, hz * .86f, .035f)
                .Link(t + .23f, hz * 1.13f, .027f);
        }
        return wave.VaultEcho();
    }

    private static Wave Crowd()
    {
        var wave = new Wave(2.15f)
            .Thud(0).Brass(.015f, 106)
            .Noise(0, .62f, 115, 380, 2.2f, .17f)
            .Noise(0, .58f, 330, 840, .71f, .12f)
            .Noise(0, .49f, 860, 2260, .15f, .18f);
        var rng = new Random(38);
        for (int i = 0; i < 80; i++)
        {
            float t = rng.NextSingle() * .48f;
            float hz = 121 + rng.NextSingle() * 189;
            float dest = hz * (.79f + rng.NextSingle() * .34f);
            float length = .13f + rng.NextSingle() * .29f;
            wave.Tone(t, hz, length, .047f, dest, .38f, .13f)
                .Tone(t, 2*hz, length, .024f, 2*dest, .38f, .13f);
        }
        return wave.VaultEcho();
    }

    // Exponentially damped oscillators and filtered noise transients.
    private sealed class Wave
    {
        private const int Rate = 24000;
        private readonly float[] data;
        private readonly Random rng = new(804);

        public Wave(float duration) => data = new float[(int)(duration * Rate)];

        public Wave Tone(float at, float hz, float decay, float gain,
            float target = 0, float sweep = .1f, float rise = .001f)
        {
            int start = (int)(at * Rate);
            int stop = Math.Min(data.Length, start + (int)(Rate * (rise + 6 * decay)));
            float phase = 0, fall = MathF.Exp(-1 / (Rate * decay));
            for (int i = start; i < stop; i++)
            {
                float t = (i - start) / (float)Rate;
                float f = target == 0 ? hz : hz + (target - hz) * MathF.Min(1, t / sweep);
                phase += MathF.Tau * f / Rate;
                if (phase >= MathF.Tau) phase -= MathF.Tau;
                data[i] += gain * MathF.Min(1, t / rise) * MathF.Sin(phase);
                if (t >= rise) gain *= fall;
            }
            return this;
        }

        public Wave Noise(float at, float decay, float low, float high, float gain, float rise = .001f)
        {
            float a = 1 - MathF.Exp(-MathF.Tau * low / Rate);
            float b = 1 - MathF.Exp(-MathF.Tau * high / Rate);
            float lo = 0, hi = 0, fall = MathF.Exp(-1 / (Rate * decay));
            int start = (int)(at * Rate);
            for (int i = start; i < data.Length && gain > .001f; i++)
            {
                float x = rng.NextSingle() * 2 - 1;
                lo += a * (x - lo);
                hi += b * (x - hi);
                float t = (i - start) / (float)Rate;
                data[i] += (hi - lo) * gain * MathF.Min(1, t / rise);
                if (t >= rise) gain *= fall;
            }
            return this;
        }

        public Wave Link(float at, float hz, float gain) =>
            Noise(at, .008f, 1250, 5690, gain * .64f)
            .Tone(at, hz, .055f, gain).Tone(at, hz * 1.51f, .039f, gain * .49f)
            .Tone(at, hz * 2.69f, .024f, gain * .38f);
        public Wave Click(float at, float gain = 1) =>
            Noise(at, .006f, 900, 5700, gain).Tone(at, 560, .012f, .48f * gain, 370, .024f);
        public Wave Thud(float at) =>
            Tone(at, 178, .039f, .76f, 62, .047f).Tone(at, 81, .06f, .34f);
        public Wave Brass(float at, float hz) =>
            Tone(at, hz, .29f, .69f).Tone(at, hz * 1.012f, .23f, .18f)
            .Tone(at, hz * 2.58f, .13f, .29f).Tone(at, hz * 4.21f, .075f, .27f);

        public Wave VaultEcho() => Echo(.061f, .29f).Echo(.103f, .24f).Echo(.167f, .21f);

        public Wave Echo(float delay, float gain)
        {
            int offset = (int)(delay * Rate);
            for (int i = offset; i < data.Length; i++) data[i] += gain * data[i - offset];
            return this;
        }

        public AudioStreamWav Render(float peak, bool loop = false)
        {
            // Keep the opening fade on first entry only. Blend back to a sustained
            // section of the room tone at the loop point so the drone never cuts.
            int loopBegin = loop ? Rate * 3 : 0;
            if (loop)
                for (int i = 0; i < Rate; i++)
                {
                    int tail = data.Length - Rate + i;
                    float k = i / (float)Rate;
                    data[tail] += (data[loopBegin - Rate + i] - data[tail]) * k * k * (3 - 2 * k);
                }
            float max = .001f;
            foreach (float v in data) max = MathF.Max(max, MathF.Abs(v));
            float scale = peak * short.MaxValue / max;
            byte[] bytes = new byte[data.Length * (loop ? 4 : 2)];
            int cursor = 0;
            void Write(float value)
            {
                short s = (short)(scale * value);
                bytes[cursor++] = (byte)s;
                bytes[cursor++] = (byte)(s >> 8);
            }
            for (int i = 0; i < data.Length; i++)
            {
                if (loop)
                {
                    // Unequal left/right reflections in the vault.
                    Write(.78f * data[i] + .22f * data[Math.Max(0, i - 742)]);
                    Write(.78f * data[i] + .22f * data[Math.Max(0, i - 1163)]);
                }
                else Write(data[i] * MathF.Min(1, (data.Length - 1 - i) / (Rate * .01f)));
            }
            return new AudioStreamWav
            {
                Format = AudioStreamWav.FormatEnum.Format16Bits,
                MixRate = Rate, Data = bytes, Stereo = loop, LoopBegin = loopBegin, LoopEnd = data.Length,
                LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled
            };
        }
    }
}
