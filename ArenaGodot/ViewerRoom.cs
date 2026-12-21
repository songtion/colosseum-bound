using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

// An opt-in room on a single LAN adapter. No game objects, files or wallet access.
// A seat is identified by the fighter kind, never by the order of the display.
internal sealed class ViewerRoom : IDisposable
{
    public sealed record Seat(int Kind, string Name, string Job, string Odds);
    public sealed record Bet(string Name, int Kind);
    public string Url { get; }

    readonly object gate = new();
    readonly Dictionary<string,string> names = new();
    readonly Dictionary<string,Bet> picks = new();
    readonly Dictionary<string,(int Hits,int Total)> scores = new();
    Seat[] seats = Array.Empty<Seat>();
    int[] survivors;
    int day, goal;
    string conditions="",fixture="";
    bool open;

    readonly TcpListener listener;
    readonly CancellationTokenSource shutdown = new();
    readonly SemaphoreSlim slots = new(48);
    readonly string host, path;
    readonly byte[] key = RandomNumberGenerator.GetBytes(32);
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    static readonly byte[] PageBytes = Encoding.UTF8.GetBytes(Page);

    public ViewerRoom(bool loopback=false)
    {
        var ip = loopback ? IPAddress.Loopback : LanAddress();
        host = ip + ":24681";
        path = "/" + Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant() + "/";
        Url = "http://" + host + path;
        listener = new TcpListener(ip, 24681);
        try { listener.Start(64); }
        catch { listener.Stop(); throw; }
        _ = Task.Run(() => Listen(shutdown.Token));
    }

    static IPAddress LanAddress()
    {
        static bool Private(IPAddress ip)
        {
            if (ip.AddressFamily != AddressFamily.InterNetwork) return false;
            var b = ip.GetAddressBytes();
            return b[0]==10 || (b[0]==172 && b[1] is >=16 and <=31) || (b[0]==192 && b[1]==168);
        }
        return NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus==OperationalStatus.Up && n.NetworkInterfaceType!=NetworkInterfaceType.Loopback)
            .Select(n => n.GetIPProperties())
            .OrderByDescending(p => p.GatewayAddresses.Any(g => g.Address.AddressFamily==AddressFamily.InterNetwork))
            .SelectMany(p => p.UnicastAddresses).Select(a => a.Address)
            .FirstOrDefault(Private) ?? IPAddress.Loopback;
    }

    public void WaitForGate(int day,string notice="계약과 공용주를 정하는 중이야. 조건이 정해지면 지목할 수 있어.",string fixture="")
    {
        lock(gate)
        {
            this.day=day;goal=0;conditions=notice;this.fixture=fixture;
            seats=Array.Empty<Seat>();picks.Clear();survivors=null;open=false;
        }
    }
    public void Open(int day, int goal, Seat[] seats,string conditions="",string fixture="")
    {
        lock(gate)
        {
            this.day=day; this.goal=goal; this.seats=seats.ToArray();this.conditions=conditions;this.fixture=fixture;
            picks.Clear(); survivors=null; open=true;
        }
    }

    public Bet[] Read(bool close=false)
    {
        lock(gate)
        {
            if(close) open=false;
            return picks.Values.ToArray();
        }
    }

    public void Finish(int[] survivors)
    {
        lock(gate)
        {
            if(this.survivors!=null) return;
            open=false;
            this.survivors=survivors.ToArray();
            foreach(var (id,bet) in picks)
            {
                var (hits,total)=scores.GetValueOrDefault(id);
                scores[id]=(hits+(this.survivors.Contains(bet.Kind)?1:0),total+1);
            }
        }
    }

    public void Dispose()
    {
        lock(gate) open=false;
        shutdown.Cancel();
        listener.Stop();
    }

    // The cookie belongs to one browser for the life of this room. Unused cookies
    // need no server-side entries. Only a first successful bet reserves a name.
    string Sign(string token) => Convert.ToHexString(HMACSHA256.HashData(key,Encoding.ASCII.GetBytes(token)))[..32];

    string Session(string cookies, out string setCookie)
    {
        setCookie="";
        foreach (string pair in cookies.Split(';',StringSplitOptions.TrimEntries))
        {
            if(!pair.StartsWith("seat=",StringComparison.Ordinal) || pair.Length!=69) continue;
            string id=pair[5..37];
            if(pair[37..]==Sign(id)) return id;
        }
        string fresh=Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        setCookie="Set-Cookie: seat="+fresh+Sign(fresh)+"; Path="+path+"; HttpOnly; SameSite=Lax\r\n";
        return fresh;
    }

    sealed record Choice(string Name,int? Kind,int? Day);
    (int,object) State(string id, Choice pick)
    {
        string name=pick?.Name?.Trim().Normalize() ?? "";
        lock(gate)
        {
            names.TryGetValue(id, out string own);
            if(pick!=null)
            {
                if(!open || pick.Day!=day) return (409,new {error="베팅 마감. 다음 경기를 기다려 줘."});
                if(name.Length is 0 or >10 || name.Any(c => !char.IsLetterOrDigit(c) && c!='_' && c!='-'))
                    return (400,new {error="이름은 한글, 영문, 숫자, _ 또는 - 로 1~10자까지 가능해."});
                if(pick.Kind is not int kind || !seats.Any(s => s.Kind==kind))
                    return (400,new {error="출전 선수를 다시 골라 줘."});
                if(own==null)
                {
                    if(names.Count>=256) return (409,new {error="관중석 256석이 모두 찼어."});
                    if(names.Values.Contains(name,StringComparer.OrdinalIgnoreCase))
                        return (409,new {error="이미 사용 중인 이름이야."});
                    names.Add(id,name);
                    own=name;
                }
                if(own!=name) return (409,new {error="이 방에서는 처음 사용한 이름으로 참여해 줘."});
                picks[id]=new Bet(own,kind);
            }
            picks.TryGetValue(id,out var bet);
            var (hits,total)=scores.GetValueOrDefault(id);
            int percent=total==0 ? 0 : (int)Math.Round(100d*hits/total);
            return (200,new {day,goal,open,seats,conditions,fixture,name=own??"",kind=bet?.Kind??-1,survivors,hits,total,percent});
        }
    }

    async Task Listen(CancellationToken stop)
    {
        long until=0;
        int requests=0;
        try
        {
            while(!stop.IsCancellationRequested)
            {
                var client=await listener.AcceptTcpClientAsync(stop).ConfigureAwait(false);
                long now=Environment.TickCount64;
                if(now>=until) { until=now+1000; requests=0; }
                if(++requests>320 || !slots.Wait(0)) { client.Dispose(); continue; }
                _=Serve(client,stop);
            }
        }
        catch(Exception e) when(stop.IsCancellationRequested && e is SocketException or ObjectDisposedException or OperationCanceledException) { }
    }

    // A single bounded request per connection. Only the invitation page, its
    // state and an application/json pick are reachable. Never serve local files.
    async Task Serve(TcpClient client,CancellationToken stop)
    {
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop);
        timeout.CancelAfter(4000);
        var ct=timeout.Token;
        try
        {
            using var stream=client.GetStream();
            var buffer=new byte[4096];
            int used=0, end;
            while(true)
            {
                int n=await stream.ReadAsync(buffer.AsMemory(used),ct).ConfigureAwait(false);
                if(n==0) return;
                used+=n;
                end=buffer.AsSpan(0,used).IndexOf("\r\n\r\n"u8);
                if(end>=0) break;
                if(used>=buffer.Length) return;
            }
            var lines=Encoding.ASCII.GetString(buffer,0,end).Split("\r\n");
            var headers=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach(var line in lines.Skip(1))
            {
                int sep=line.IndexOf(':');
                if(sep<1 || !headers.TryAdd(line[..sep].Trim(),line[(sep+1)..].Trim())) return;
            }
            string Header(string key)=>headers.GetValueOrDefault(key,"");
            var req=lines[0].Split(' ');
            string cookie="";
            async Task Reply(int status,object body)
            {
                bool html=body==null;
                var bytes=html ? PageBytes : JsonSerializer.SerializeToUtf8Bytes(body,Json);
                string head="HTTP/1.1 "+status+(status==200?" OK":" Error")+"\r\n"+
                    "Content-Type: "+(html?"text/html":"application/json")+"; charset=utf-8\r\n"+
                    "Content-Length: "+bytes.Length+"\r\nConnection: close\r\nCache-Control: no-store\r\n"+
                    "Referrer-Policy: no-referrer\r\nX-Content-Type-Options: nosniff\r\n"+
                    "Content-Security-Policy: default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'\r\n"+
                    cookie+"\r\n";
                await stream.WriteAsync(Encoding.ASCII.GetBytes(head),ct).ConfigureAwait(false);
                await stream.WriteAsync(bytes,ct).ConfigureAwait(false);
            }
            if(req.Length!=3 || Header("Host")!=host || headers.ContainsKey("Transfer-Encoding") ||
                (headers.ContainsKey("Origin") && Header("Origin")!="http://"+host))
            { await Reply(403,new {error="초대 주소를 확인해 줘."}); return; }

            if(req[0]=="GET" && req[1]==path[..^1])
            {
                await stream.WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.1 302 Found\r\nLocation: "+path+"\r\nCache-Control: no-store\r\nConnection: close\r\nContent-Length: 0\r\n\r\n"),ct);
                return;
            }
            bool page=req[0]=="GET" && req[1]==path;
            bool state=req[0]=="GET" && req[1]==path+"state";
            bool post=req[0]=="POST" && req[1]==path+"bet";
            if(!page && !state && !post)
            { await Reply(404,new {error="초대 주소를 확인해 줘."}); return; }
            string id=Session(Header("Cookie"),out cookie);
            if(page) { await Reply(200,null); return; }
            Choice choice=null;
            if(post)
            {
                if(cookie!="" || !Header("Content-Type").Split(';')[0].Trim().Equals("application/json",StringComparison.OrdinalIgnoreCase)
                    || !int.TryParse(Header("Content-Length"),out int length) || length is <1 or >512)
                { await Reply(400,new {error="페이지를 다시 열어 줘."}); return; }
                var data=new byte[length];
                int have=Math.Min(used-end-4,length);
                Array.Copy(buffer,end+4,data,0,have);
                if(have<length) await stream.ReadExactlyAsync(data.AsMemory(have),ct).ConfigureAwait(false);
                try { choice=JsonSerializer.Deserialize<Choice>(data,Json); }
                catch(JsonException) { }
                if(choice==null) { await Reply(400,new {error="입력 내용을 확인해 줘."}); return; }
            }
            var (code,answer)=State(id,choice);
            await Reply(code,answer);
        }
        catch(Exception e) when(e is IOException or SocketException or OperationCanceledException or ObjectDisposedException or ArgumentException) { }
        finally { client.Dispose(); slots.Release(); }
    }

    const string Page = """
<!doctype html>
<html lang="ko">
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>콜로세움 바운드 · 관중석</title>
<style>
*{box-sizing:border-box}
body{margin:0;background:radial-gradient(ellipse at top,#351818,transparent 480px),#110f10;color:#f6ead7;font:16px/1.5 system-ui,sans-serif;word-break:keep-all}
main{max-width:580px;margin:auto;padding:24px 16px 40px}
header{display:flex;align-items:center;justify-content:space-between;border-bottom:1px solid #835c3b;padding-bottom:12px;font-weight:bold;font-size:13px;letter-spacing:.08em;color:#e0b679}
#badge{letter-spacing:0;color:#ddd0bf}#badge.live{color:#8cd6ba}
h1{font-size:27px;margin:22px 0 2px;letter-spacing:-.05em}
p{color:#cebaa5;font-size:14px;margin:3px 0 14px}
label{font-size:13px;color:#dab78d;display:block}
input{background:#140e0d;border:1px solid #715440;color:#f7ead6;padding:10px 12px;width:100%;font:inherit;font-size:16px;border-radius:5px;margin-top:4px}
input:read-only{border-color:#49372a;color:#b6a28d}
#choices{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:9px;margin-top:14px}
button{position:relative;padding:11px 10px;background:linear-gradient(135deg,#332623,#221919);border:1px solid #624433;border-radius:6px;color:inherit;font:inherit;text-align:left;cursor:pointer;overflow:hidden;touch-action:manipulation}
button:disabled{cursor:default;opacity:.67}
button[aria-pressed=true]{box-shadow:inset 0 0 0 1px #ffd292;background:#512b1f;border-color:#ffd292;opacity:1}
button.live{color:#ace2c7;border-color:#86c2a4;opacity:1}
button b{display:block;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;font-size:18px}
button small{color:#c1afa0;font-size:13px}
button strong{display:block;float:right;color:#ffca6f}
button i{font:700 12px system-ui;display:block;color:#deb789;margin-bottom:5px}
#status{margin:15px 0 0;padding:10px 12px;background:#261c19;border-left:3px solid #c79751;color:#ffdc99;font-weight:700;line-height:1.4}
#record{margin:0;padding:6px 12px;color:#9cdbbd;background:#18231d;border-left:3px solid #6db392;font-size:14px}
#notice{color:#ffae98;margin:6px 0 0}
</style>
<main>
<header><span>◆ 콜로세움 바운드 &nbsp; / &nbsp; 관중석</span><span id="badge">접속 중</span></header>
<h1 id="title">생존 예측</h1>
<p id="help">경기 정보를 불러오는 중이야.</p>
<label>관중 이름<input id="nick" maxlength="10" placeholder="처음 사용한 이름으로 고정돼 · 10자 이내" autocomplete="off"></label>
<div id="status" role="status">초대 확인 중</div>
<p id="record" hidden></p>
<p id="notice" role="alert"></p>
<div id="choices"></div>
</main>
<script>
const by=id=>document.getElementById(id), badge=by('badge'),nick=by('nick'),grid=by('choices'),note=by('notice');
let data=null,busy=false,seq=0,last='',polling=false;
function render(s){
 const stamp=JSON.stringify(s);
 if(stamp===last)return;
 last=stamp;
 if(data?.day!==s.day)note.textContent='';
 data=s;
 const done=s.survivors!==null, mine=s.seats.find(f=>f.kind===s.kind);
 const waiting=s.day>0&&s.goal===0;
 badge.textContent=waiting?'조건 확인 중':s.open?'● 베팅 중':done?'경기 종료':s.day?'베팅 마감':'대기 중';
 badge.className=s.open?'live':'';
 by('title').textContent=s.day?(s.fixture||s.day+'일 차')+(waiting?' · 지목 대기':' · 최종 '+s.goal+'인 생존'):'생존 예측';
 by('help').textContent=(s.conditions?s.conditions+'  ':'')+(waiting?'':s.open?'한 명을 누르면 바로 지목돼. 마감 전까지 바꿀 수 있어.':done?'살아남은 검투사를 확인해 봐.':s.day?'마감됐어. 전투가 끝나면 결과가 표시돼.':'다음 경기가 열릴 때까지 기다려 줘.');
 if(s.name){nick.value=s.name;note.textContent='';}
 nick.readOnly=!!s.name;
 const summary=mine?'#'+(mine.kind+1)+' '+mine.name:'';
 by('status').textContent=waiting?'지목 준비 중':mine?(done?(s.survivors.includes(s.kind)?'적중  ·  ':'실패  ·  '):'내 지목  ·  ')+summary:s.open?'누가 살아남을까?':s.day?'이번 경기는 지목하지 않았어.':'경기 대기 중';
 by('record').hidden=!done||!s.total;
 by('record').textContent='누적 적중률 '+s.percent+'%　·　적중 '+s.hits+'회 / 참여 '+s.total+'회';
 grid.replaceChildren();
 for(const f of s.seats){
  const b=document.createElement('button'),selected=f.kind===s.kind,alive=done&&s.survivors.includes(f.kind);
  b.setAttribute('aria-pressed',String(selected));b.disabled=!s.open;
  if(alive)b.className='live';
  for(const [tag,text] of [['i','#'+(f.kind+1)+(selected?' · 내 지목':'')+(alive?' · 생존':'')],['b',f.name],['strong',f.odds],['small',f.job]]){
   const t=document.createElement(tag);t.textContent=text;b.append(t);
  }
  b.onclick=()=>send({day:s.day,kind:f.kind,name:nick.value.trim()});
  grid.append(b);
 }
}
async function send(pick){
 if(busy || (!pick && polling))return;
 if(!pick)polling=true;
 if(pick&&!pick.name){note.textContent='관중 이름을 먼저 입력해 줘.';nick.focus();return}
 if(pick){busy=true;note.textContent=''}
 const id=++seq, abort=new AbortController(), timer=setTimeout(()=>abort.abort(),4500);
 try{
  const r=await fetch(pick?'bet':'state',{signal:abort.signal,...(pick?{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(pick)}:{})});
  const s=await r.json();
  if(id!==seq)return;
  if(!r.ok){note.textContent=s.error;return}
  render(s);
 }catch{
  if(id===seq){badge.textContent='연결 확인 중';badge.className='';last=''}
 }finally{clearTimeout(timer);if(pick)busy=false;else polling=false}
}
send();
setInterval(()=>{if(!document.hidden)send()},1700+Math.random()*450);
document.addEventListener('visibilitychange',()=>{if(!document.hidden)send()});
</script>
</html>
""";
}
