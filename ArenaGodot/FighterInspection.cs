using Godot;
using System;
using V=Godot.Vector2;

public partial class Game
{
    static readonly Color[] AttributeColors={new("ff8d70"),new("a9dd77"),new("8bc9ff")};

    Fighter dismissedPreview;
    void CloseInspection()
    {
        pinnedFighter=hover=null;
        // X may be above another fighter. Wait until the pointer leaves that
        // fighter before offering the same preview again. Clicking still works.
        dismissedPreview=UnderPointer();
    }

    void UpdateInspection()
    {
        bool inspect=arena.Visible && !help && !viewerPanel && !RoyalIntro && !BottleModal &&
            (phase==Phase.Betting || phase==Phase.Fight && paused && aim<0);
        if(!inspect || pinnedFighter is {Alive:false})pinnedFighter=null;
        bool cover=pinnedFighter!=null && InspectRect(pinnedFighter).HasPoint(mouse);
        lookTarget=!cover && (inspect || arena.Visible && !help && phase==Phase.Fight && idleTime<.65f)
            ? UnderPointer():null;
        if(!inspect || pinnedFighter!=null || lookTarget!=dismissedPreview)dismissedPreview=null;
        hover=inspect?pinnedFighter??(lookTarget==dismissedPreview?null:lookTarget):null;
    }

    bool ExtraInspection(Fighter f)=>match.Royal==5 && f.HasArt || f.Pressured || f.Kind==match.Bribed;

    Rect2 InspectRect(Fighter f)
    {
        // Place against the far edge so the selected model stays in sight.
        const int w=600;
        bool left=actors[f.Kind].Base.X>800;
        float x=left?(streamerMode && phase==Phase.Betting?224:14):1600-w-14;
        int h=396+(ExtraInspection(f)?38:0);
        return new Rect2(x,Math.Min(112,524-h),w,h);
    }
    Rect2 InspectClose(Fighter f)
    {
        var r=InspectRect(f);
        return new Rect2(r.End.X-48,r.Position.Y+10,34,34);
    }

    void Inspect(Fighter f)
    {
        bool pinned=f==pinnedFighter,enchanted=match.Royal==5 && f.HasArt;
        bool ordered=f.Pressured || f.Kind==match.Bribed;
        var sheet=InspectRect(f);
        float x=sheet.Position.X,y=sheet.Position.Y,w=sheet.Size.X;
        Rect2 R(float px,float py,float pw,float ph)=>new(x+px,y+py,pw,ph);
        void Fill(float px,float py,float pw,float ph,Color c)=>pen.DrawRect(R(px,py,pw,ph),c);
        void Put(string s,float px,float py,int size,Color color,int align=-1,float limit=1000)=>
            Text(s,x+px,y+py,size,color,align,limit);
        void Rank(int rank,float px,float py)=>Put(rank+"위",px,py,15,RankColor(rank),1,40);

        var accent=AttributeColors[f.Group];
        Slab(R(3,5,w,sheet.Size.Y),new Color("060404be"));
        Box(sheet,new Color("181312"),pinned?Yellow:Brass);
        Fill(10,9,w-20,37,new Color("2b1d18"));
        Fill(13,45,w-26,1,Bronze);
        string name=(f.Legend?"★ ":"")+f.Name+(f.Survived>0?" "+Roman(f.Survived+1):"");
        Put(name+"  ·  "+f.Job,20,27,22,f.Legend?LegendGold:White,-1,260);
        PaintIcon(WeaponStart+f.Kind,R(280,11,32,32),Brass);
        Put(f.Weapon+"  ·  "+f.Profile,319,28,15,Soft,-1,176);
        if(pinned)
        {
            Put("고정",w-60,27,16,Yellow,1);
            var close=InspectClose(f);
            bool hot=close.HasPoint(mouse);
            Slab(close.Grow(-3),hot?Wine:Ink,3);
            var mid=close.GetCenter();
            foreach(int i in new[]{1,-1})
            {
                var d=new V(6,i*6);
                pen.DrawLine(mid-d,mid+d,hot?White:Brass,2);
            }
        }
        else Put("클릭 고정",w-19,27,15,Brass,1,90);

        // A live roster portrait, one health value and a short price/power line.
        Fill(17,55,116,134,Bronze);
        Fill(19,57,112,130,Ink);
        var bust=R(20,58,110,110);
        pen.DrawRect(bust,accent.Darkened(.81f));
        pen.DrawCircle(bust.GetCenter(),52,accent.Darkened(.74f));
        pen.DrawArc(bust.GetCenter(),51,0,Mathf.Tau,50,new Color(accent,.26f),1);
        if(actors[f.Kind].Body.Portrait is {} portrait)pen.DrawTextureRect(portrait,bust,false);
        Fill(20,162,110,24,new Color("361116"));
        Fill(20,162,110f*f.Hp/f.MaxHp,24,new Color("a32a30"));
        Put($"{f.Hp} / {f.MaxHp}",75,174,16,White,0,106);

        Put($"전투력 {f.Power}",148,70,19,White,-1,111);
        Rank(RankOf(f,g=>g.Power),293,70);
        Put(Run.FormatOdds(run.OddsQuarters(f)),373,70,18,Yellow,1,77);
        Fill(148,86,225,1,Bronze);
        var (lo,hi)=Battle.BaseDamageRange(f);
        StatIcon(3,R(148,93,40,40));
        Put("기본 피해",196,103,15,Brass);
        Put($"{lo}–{hi}",330,105,20,White,1,69);
        Rank(RankOf(f,g=>g.Attack),373,105);
        Put($"{Fighter.AttackTypes[f.Group]}  ·  공격력 {f.Attack}",196,126,15,Soft,-1,176);
        StatIcon(4,R(148,143,40,40));
        Put("방어력",196,153,15,Brass);
        Put(f.Defense+"%",330,155,20,White,1,70);
        Rank(RankOf(f,g=>g.Defense),373,155);
        Put(Fighter.ArmorTypes[f.Group]+"  ·  체력 "+RankOf(f,g=>g.MaxHp)+"위",196,176,15,Soft,-1,177);

        void Stat(int k,int amount,Func<Fighter,float> key)
        {
            int by=54+46*k;
            bool main=f.Group==k;
            var c=AttributeColors[k];
            Fill(386,by,197,43,main?c.Darkened(.77f):Ink);
            if(main)pen.DrawRect(R(386,by,197,43),c.Darkened(.24f),false,1);
            StatIcon(k,R(390,by+3,36,36));
            Put(Fighter.Groups[k],434,by+21,17,main?c:Soft);
            Put(amount.ToString(),509,by+21,21,White,1,40);
            Rank(RankOf(f,key),575,by+21);
            if(main)Put("주",531,by+21,15,Yellow,0);
        }
        Stat(0,f.Strength,g=>g.Strength);
        Stat(1,f.Agility,g=>g.Agility);
        Stat(2,f.Intellect,g=>g.Intellect);

        // Class determines affinity even if equipment raises a different stat higher.
        var tags=Tags(f);
        float tx=17;
        void Chip(string text,Color tint)
        {
            float width=16+text.Length*15;
            Fill(tx,199,width,26,tint.Darkened(.78f));
            Put(text,tx+width/2,212,15,tint,0,width-5);
            tx+=width+6;
        }
        if(f.Legend)Chip("전설",LegendGold);
        foreach(var tag in tags.Strong)Chip(tag,RankGood);
        if(tags.Weak!=null)Chip(tags.Weak,RankBad);
        if(tx==17)Chip("평범",Soft);
        if(match.MatchupsOn)
        {
            Put(Fighter.Groups[f.Group]+" 타입",388,212,16,accent,1,92);
            Put(Fighter.Groups[(f.Group+1)%3]+"에 강함",485,212,15,RankGood,1,89);
            Put(Fighter.Groups[(f.Group+2)%3]+"에 약함",581,212,15,RankBad,1,89);
        }
        else Put("주 능력  "+Fighter.Groups[f.Group],580,212,16,accent,1);
        Fill(15,232,w-30,1,Bronze);

        int abilityIcon=f.HasArt?ArtStart+f.ArtId:ElementStart+f.WeaponElement;
        int passiveIcon=f.HasFinisher?UltimateStart+f.Kind:PassiveStart+f.PassiveId;
        int temperIcon=TemperStart+f.TemperIndex;
        void Ability(int i,int icon,string label,string title,string detail,Color tint)
        {
            int sy=256+37*i;
            Fill(14,sy-16,w-28,33,i%2==0?Ink:new Color("251a16"));
            Fill(14,sy-16,4,33,tint);
            PaintIcon(icon,R(20,sy-15,30,30),tint,i==2 && f.PassiveSpent?.5f:1);
            Put(label,55,sy,14,Soft,-1,44);
            Put(title,103,sy,16,tint,-1,146);
            Put(detail,256,sy,15,White,-1,319);
        }
        if(f.HasArt)
            Ability(0,abilityIcon,"공격",f.ArtName+"  "+f.ArtCooldown.ToString("0.#")+"초",f.ArtDesc,ArtTint);
        else
            Ability(0,abilityIcon,"공격",f.ElementName+"  누적",f.ElementDesc,AilmentFxColors[f.WeaponElement]);
        Ability(1,SkillStart+f.Kind,"스킬",f.Skill+"  "+f.Cooldown.ToString("0.#")+"초",f.SkillDesc,Brass);
        Ability(2,passiveIcon,"패시브",f.EquippedPassive+(f.PassiveSpent?" · 소진":" · 1회"),f.EquippedTrigger,PassiveTint);
        Ability(3,temperIcon,"성격",f.Personality,f.PersonalityDesc,Cyan);
        if(enchanted)
            Ability(4,ElementStart+f.WeaponElement,"무기고",f.ElementName+"  누적",f.ElementDesc,AilmentFxColors[f.WeaponElement]);
        else if(ordered)
        {
            var target=match.Fighters.Find(g=>g.Kind==match.BribeTarget);
            if(f.Pressured)
                Ability(4,ThreatIcon,"거래","협박","첫 6초간 근접 우선 · 방어력 −20%",Red);
            else
                Ability(4,BribeIcon,"거래","매수","첫 6초간 "+target?.Name+" 추격"+(f.Personality=="앙심"?" · 피격 시 보복":""),Yellow);
        }
        if(run.Cards.Count>0)FitStamps(f);
    }
}
