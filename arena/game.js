(() => {
'use strict';
const C=ArenaCombat,L=Ledger,F=Flight,D=Field;
const $=id=>document.getElementById(id), {icon:I,face,perks,arms,hydrate}=Art;
const goods=[
  {k:'potion',n:'회복약',d:'체력 45% 회복'},
  {k:'sword',n:'화염검',d:'공격력 +40%'},
  {k:'armor',n:'강철 방패',d:'방어 +35%p'}
];
const debts=[240,320,420,510,610];
const names=['체력','공격','방어','공속','이속','사거리','치명타','패링','회피'];
const statIcons=['heart','sword','shield','speed','dodge','spear','cross','duo','dodge'];
const rules=[
  ['spark','선취점','가장 먼저 상대를 처치','+4G'],
  ['duo','최다 킬','처치 수 1위 · 동률이면 먼저 달성한 선수','×2 + 6G'],
  ['helm','생존','마지막까지 살아남음','×2 + 8G'],
  ['crown','영웅','생존과 최다 킬을 모두 달성','×3 + 12G'],
  ['sword','합작','두 선수가 같은 상대에게 처치와 도움 기록','×2 + 6G'],
  ['crest','동반 생존','두 선수가 모두 생존','×3 + 18G']
];
let game,modal='',audio,sound=true,simClock=0,last=0,hold=0,uiAge=0,notice,drag=null,skip=false;
const cv=$('field');
const W=()=>game.s.fighters,who=()=>W()[game.focused],due=()=>debts[Math.floor((game.day-1)/4)],count=id=>game.picks.filter(k=>k===id).length;
const money=x=>x.toLocaleString('ko-KR')+' G';
const cost=()=>game.throws===0?0:15;
const good=k=>goods.find(x=>x.k===k);
const txt=(el,t)=>{if(el.textContent!==String(t))el.textContent=t};
const html=(el,t)=>{if(el._value!==t){el._value=t;el.innerHTML=t;hydrate(el)}};
function fit(){
  const zoom=Math.min(innerWidth/1584,innerHeight/900);
  $('game').style.transform='translate(-50%,-50%) scale('+zoom+')';
}
addEventListener('resize',fit);fit();
function context(){
  try{if(!audio&&window.AudioContext)audio=new AudioContext();if(audio?.state==='suspended')audio.resume()}catch{}
}
function tone(fr,d=.09,v=.035,end=fr,type='triangle',delay=0){
  if(!sound||!audio||skip)return;
  const now=audio.currentTime+delay,osc=audio.createOscillator(),gain=audio.createGain();
  osc.type=type;osc.frequency.setValueAtTime(fr,now);osc.frequency.exponentialRampToValueAtTime(end,now+d);
  gain.gain.setValueAtTime(v,now);gain.gain.exponentialRampToValueAtTime(.0001,now+d);
  osc.connect(gain);gain.connect(audio.destination);osc.start(now);osc.stop(now+d+.03);
}
function chime(n=1){
  for(let i=0;i<n;i++)tone(550*1.25**i,.24,.055,555*1.25**i,'sine',i*.06)
}
function beep(){tone(340,.06,.04,540)}
function toast(m){clearTimeout(notice);txt($('toast'),m);$('toast').className='show';notice=setTimeout(()=>$('toast').className='',1850)}
function newDay(old=null){
  const day=old?old.day+1:1,limit=day%2?3:2;
  const seed=(Math.random()*4294967296)>>>0;
  const s=C.create(seed,limit,old?old.s.fighters.filter(a=>a.alive):[]);
  const rule=day===1?4:2+((day-2)*7+3)%10;
  const levels=L.relics.map((_,i)=>Number(i<2||i===rule));
  game={s,day,seed,mode:'bet',picks:[],focused:0,hover:null,throws:0,chosen:null,drop:null,aim:null,
    speed:old?.speed||1,wallet:old?.wallet||0,ticket:null,earned:0,spent:0,rule,levels,lines:[],announcement:'',first:0};
  D.clear();modal='';$('overlay').hidden=true;drag=null;skip=false;hold=0;uiAge=0;
  $('toast').className='';$('detail')._value=null;
  renderAll();
}
function updateHeader(){
  const d=game.day,n=(d-1)%4;
  txt($('day'),d+'일차');
  html($('round'),'<span>'+(n+1)+'/4 경기</span>'+[0,1,2,3].map(k=>'<i class="'+(k<n?'done':k===n?'on':'')+'"></i>').join(''));
  txt($('gold'),money(game.wallet));
  const total=due();
  txt($('debt'),money(total));
  txt($('debt').previousElementSibling,(d+3-n)+'일차 상환금');
  $('progress').style.width=Math.min(100,game.wallet*100/total)+'%';
  $('progress').classList.toggle('full',game.wallet>=total);
  $('progress').parentElement.title=d+3-n+'일차 경기 후 상환 · '+(game.wallet>=total?'상환 가능':money(total-game.wallet)+' 부족');
  txt($('speed'),game.speed+'×');
}
function row(f){
  const live=game.mode!=='bet',sel=f.id===game.focused,ch=count(f.id);
  const num=ch?'<span class="chipMark">'+I('chip')+(ch>1?'<em>2</em>':'')+'</span>':f.id+1;
  const detail=live?'<div class="health"><em style="width:'+100*f.hp/f.maxHp+'%"></em></div>':'<small>'+f.job+(f.streak?' · 재출전':'')+'</small>';
  const status=live?'<span class="live"><strong>'+(f.alive?f.hp+' HP':f.rank+'위')+'</strong><span>'+f.kills+'킬 '+f.assists+'도움</span></span>':'<span class="pwr">'+I('power')+f.startPower+'</span>';
  return '<button class="row'+(sel?' selected':'')+(f.alive?'':' dead')+'" data-pick="'+f.id+'" aria-pressed="'+sel+'" title="'+(f.id+1)+'번 '+f.job+' · '+f.weapon+' · '+f.skill+'"><span class="rowNum">'+num+'</span>'+face(f)+'<span><b>'+f.name+'</b>'+detail+'</span>'+status+'</button>';
}
function roster(){html($('rows'),W().map(row).join(''))}
function values(f){return [f.hp+'/'+f.maxHp,f.atk,f.def+'%',f.speed.toFixed(2),f.move,f.range,f.crit+'%',f.parry+'%',f.dodge+'%']}
function details(){
  const f=who(),bet=game.mode==='bet',v=values(f),full=game.picks.length===2;
  const skillReady=f.skillCd<=0?'준비':f.skillCd.toFixed(1)+'초';
  const number='<small>'+(f.id+1)+'번</small>';
  const a='<div class="info">'+face(f)+'<div><div class="job" style="--c:'+Heroes.colors[f.kind]+'">'+f.job+(f.streak?' · '+f.streak+'일 생존':'')+'</div><h3>'+f.name+number+'</h3><div class="power" title="공격력, 공격 속도, 치명타, 사거리, 체력과 방어 능력을 합산한 비교용 수치">'+I('power')+(bet?'전투력':'현재 전투력')+' <b>'+(bet?f.startPower:Math.round(f.power*Math.sqrt(f.hp/f.maxHp)))+'</b></div></div></div>';
  const b='<div class="weapon">'+I(arms[f.kind])+'무기 <b>'+f.weapon+'</b></div>';
  const c='<div class="stats">'+[0,1,2,3,6,7,8,5].map(k=>'<div>'+I(statIcons[k])+names[k]+'<b class="'+((k===1&&f.items.sword||k===2&&f.items.armor)?'good':'')+'">'+v[k]+'</b></div>').join('')+'</div>';
  const d='<div class="desc">'+I(['duo','spark','spear','armor','dodge','wand','axe','star'][f.kind])+'<div><span>스킬 <b>'+f.skill+'</b><em>'+(bet?f.skillMaxCd+'초':f.alive?skillReady:'탈락')+'</em></span><p>'+f.skillDesc+'</p></div></div>';
  const e='<div class="desc">'+I(['shield','dodge','power','heart','crown','shield','cross','star'][f.perk])+'<div><span>특성 <b>'+f.trait+'</b></span><p>'+f.traitDesc+'</p></div></div>';
  const gear=goods.filter(k=>f.items[k.k]).map(k=>I(k.k)+k.n+(f.items[k.k]>1?'×2':'')).join(' ');
  const btn=bet?'<button id="place">'+I('chip')+(full?(count(f.id)?'칩 하나 회수':'마지막 칩 이동'):count(f.id)?'칩 하나 더 올리기':'베팅 칩 올리기')+'</button>':'<div class="status">'+(gear||'<strong>'+f.hits+' 명중</strong> · '+f.parries+' 패링 · '+f.dodges+' 회피')+'</div>';
  html($('detail'),a+b+c+d+e+btn);
}
function displayChips(){
  const live=game.mode!=='bet';
  $('clear').hidden=live;
  html($('slots'),[0,1].map((i)=>{
    const id=game.picks[i],f=W()[id];
    let a=f?face(f)+'<b>'+f.name+'</b>'+(live?'<strong>'+money(game.ticket.stats[id].paid/count(id))+'</strong>':'<small>×</small>'):'<span>선수 지목</span><small>＋</small>';
    return '<button class="slot'+(f?' filled':'')+'" data-slot="'+i+'" title="'+(live?'선수 보기':f?'칩 회수':'현재 선택한 선수에게 베팅')+'">'+I('chip')+a+'</button>'
  }).join(''));
}
function supply(){
  const g=game,live=g.mode==='fight',locked=g.throws>=2||g.wallet<cost()||g.drop||g.mode==='result';
  txt($('cost'),g.throws===2?'사용 완료':cost()?'두 번째 '+money(cost()):'첫 투척 무료');
  for(const btn of $('items').children){
    btn.classList.toggle('armed',g.chosen===btn.dataset.item);
    btn.disabled=!!locked;
  }
  txt($('throwHelp'),g.drop?'먼저 닿은 검투사가 가져갑니다':locked?g.throws>=2?'오늘의 보급품을 모두 사용했어요':'보유 골드가 부족합니다':!live?'경기 중 여기서 위로 끌어 던지세요':g.chosen?'경기장을 조준하고 놓기 · 우클릭 취소':'보급품 선택 후 조준 · 숫자 키 1~3');
  $('arena').classList.toggle('aim',!!g.chosen)
}
function preview(){
  const rule=L.relics[game.rule];
  const list=[['sword','정타','공격 명중마다','+1G'],['armor','황금 방패','패링 성공마다','+3G'],[perks[game.rule],rule.name,rule.gold?rule.condition:L.describe(game.rule),rule.gold?'+'+rule.gold+'G':'']];
  game.lines=list;
}
function feed(){
  txt($('logTitle'),game.mode==='bet'?'오늘의 특성':'발동 기록');
  txt($('passives'),'특성표');
  const pinned=game.pin&&game.pin.until>game.s.time;
  const show=pinned?[game.pin.row,...game.lines.slice(0,2)]:game.lines.slice(0,3);
  html($('lines'),show.map(([icon,title,sub,gold],idx)=>'<div class="feedRow '+(idx===0&&pinned?'pinned':idx===Number(!!pinned)&&game.mode==='fight'?'last':'')+'">'+I(icon)+'<b>'+title+'</b><small title="'+sub+'">'+sub+'</small><strong>'+gold+'</strong></div>').join(''))
}
function log(icon,title,sub='',gold=''){
  const row=[icon,title,sub,gold];
  if(title==='족보')game.pin={row,until:game.s.time+3};
  else {game.lines.unshift(row);game.lines.length=Math.min(3,game.lines.length)}
  if(!skip)feed()
}
function action(){
  const g=game,n=g.picks.length,bet=g.mode==='bet',s=g.s;
  txt($('profit'),money(g.earned));
  html($('phase'),g.chosen?I(g.chosen)+'조준 중 · 놓아서 던지기':I(bet?'helm':'duo')+(bet?'8인 개인전':'생존 '+s.remaining+'명')+' · '+s.limit+'명 남으면 종료');
  txt($('timer'),bet?'베팅 중':(s.time<10?'0':'')+s.time.toFixed(1)+'초');
  if(bet){
    txt($('hint'),n===2?'베팅 완료  ·  전투 시작을 누르세요':'검투사를 선택하고 베팅 칩을 올리세요');
    html($('outlook'),n===2?g.picks[0]===g.picks[1]?'<strong>집중 베팅</strong> · 한 선수의 수입 2배':'<strong>분산 베팅</strong> · 2인 족보 개방':n?'한 명에게 두 칩을 걸어도 돼요.':'한 명 또는 두 명에게 칩 두 개를 걸어보세요.');
    html($('go'),n===1?I('chip')+'두 번째 칩 올리기':I('start')+'전투 시작');
    $('go').disabled=false;
  }else{
    const r=L.report(g.ticket,W());
    html($('outlook'),r.bonus?'<strong>'+r.combo+'</strong><br>현재 예상 배당 +'+money(r.bonus):'족보가 완성되면 추가 배당');
    const auto=g.picks.every(i=>!W()[i].alive);
    txt($('hint'),g.chosen?'':auto?'지목한 선수 전원 탈락 · 결과 바로 보기 가능':'');
    html($('go'),g.chosen?'조준 취소':auto?'결과 바로 보기':g.drop?'보급품 투척 중':g.throws>=2?'결과 바로 보기':g.wallet<cost()?'결과 바로 보기':I('chest')+'보급품 던지기');
    $('go').disabled=!!g.drop&&!auto;
  }
}
function renderAll(){
  updateHeader();roster();details();displayChips();supply();
  if(game.mode==='bet')preview();
  feed();action()
}
function focus(id){game.focused=id;roster();details();beep()}
function putChip(id){
  if(game.mode!=='bet')return;
  const p=game.picks;
  if(p.length===2&&p.includes(id))p.splice(p.lastIndexOf(id),1);
  else if(p.length===2)p[1]=id;
  else p.push(id);
  game.focused=id;
  chime(2);renderAll()
}
function open(kind,markup,w=''){
  modal=kind;drag=null;
  $('overlay').hidden=false;
  $('dialog').className='panel '+w;
  $('dialog').innerHTML=markup;hydrate($('dialog'));
  $('dialog').scrollTop=0;
}
function close(){modal='';$('overlay').hidden=true;last=performance.now();hold=0}
const title=(k,name,canClose=true)=>'<h2>'+I(k)+name+(canClose?'<button class="close" data-act="close" aria-label="닫기">×</button>':'')+'</h2>';
function comparison(){
  const a=W().slice().sort((x,y)=>y.startPower-x.startPower);
  const head=['검투사','전투력','무기','HP','공격','방어','공속','이속','거리','치명','패링','회피','스킬','특성'];
  open('compare',title('power','검투사 전체 비교')+'<div class="compareLine head">'+head.map(v=>'<span>'+v+'</span>').join('')+'</div>'+
    a.map(f=>'<button class="compareLine '+(f.id===game.focused?'sel':'')+'" data-compare="'+f.id+'"><span>'+face(f)+(f.id+1)+' '+f.name+'</span><b>'+f.startPower+'</b><span>'+f.weapon+'</span>'+[...values(f),f.skill,f.trait].map(v=>'<span>'+v+'</span>').join('')+'</button>').join('')+
    '<p>전투력은 출전 당시 체력, 방어, 패링, 회피, 공격력, 공속, 치명타, 사거리를 반영해요. 스킬과 배치는 별도로 살펴보세요.</p><p>방어·치명·패링·회피는 확률 또는 비율, 공속은 초당 타수예요. 한 줄을 누르면 그 선수의 정보가 열려요.</p>','wide')
}
function book(){
  open('book',title('scroll','족보표')+'<p>칩 하나 기준으로 처치 +3G, 도움 +1G에 오늘의 특성 수익이 더해져요. 선수마다 가장 비싼 족보를 자동 적용해요.</p><h3>개인 족보</h3>'+table(rules.slice(0,4))+'<h3>두 선수를 지목한 경우</h3>'+table(rules.slice(4))+'<p>두 선수의 개인 정산 합계와 2인 족보 중 더 큰 금액을 지급해요. 같은 선수에게 두 칩을 걸면 개인 정산의 두 배를 받아요.</p><p>배수는 전투에서 번 돈에 적용해요. 탈락해도 이미 번 돈은 그대로 남아요.</p>')
}
function table(rows){return '<div class="table">'+rows.map(([i,t,d,g])=>'<div>'+I(i)+'<b>'+t+'</b><span>'+d+'</span><strong>'+g+'</strong></div>').join('')+'</div>'}
function traits(){
  open('traits',title('star','오늘의 특성')+'<p>내가 지목한 선수가 조건을 달성하면 즉시 골드를 받아요. 매일 세 번째 특성만 바뀌어요.</p><h3>이 경기의 보상</h3>'+table([['duo','처치','마지막 일격','+3G'],['helm','도움','처치 직전 3초 내 다른 마지막 공격자','+1G'],...[0,1,game.rule].map(i=>[perks[i],L.relics[i].name,L.describe(i),''])])+'<p>공격 한 동작에 명중 보상은 한 번만 적용돼요. 패링으로 막힌 공격은 명중에서 제외돼요.</p>')
}
function menu(paused){
  open('menu',title(paused?'pause':'crest',paused?'일시 정지':'검투장 8번석')+'<h3>8인 개인전 · 20일 동안 다섯 번 상환</h3><p>선수 명단이나 경기장을 눌러 능력치를 보고 칩 두 개를 올리세요. 두 명을 지목해도 서로 싸웁니다. 칩은 매일 지급되며 상환금에 포함돼요.</p><h3>살아남은 검투사는 다시 출전</h3><p>홀수 날은 3명, 짝수 날은 2명이 남으면 경기가 끝나요. 생존자는 남은 체력에 최대 체력의 30%를 더한 채 다음 날 등장해요. 능력치 성장이나 장비 이월은 없어요.</p><h3>보급품 던지기</h3><p>전투 중 보급품을 선택하거나 1·2·3 키를 누르세요. 투척점에서 위로 얼마나 멀리 조준하느냐에 따라 각도와 힘이 정해져요. 경기장을 클릭하거나 드래그한 뒤 놓으면 먼저 닿은 선수가 가져가요. 하루 두 번, 첫 보급은 무료이고 두 번째는 15G입니다. 우클릭으로 취소할 수 있어요.</p><h3>상환 일정</h3><p>'+debts.map((v,i)=>(i+1)*4+'일 '+v+'G').join('　')+'</p><p>Esc로 일시 정지 또는 닫기 · 스페이스로 전투 시작 또는 일시 정지</p><div class="group"><button data-act="reset">처음부터</button><button class="gold big" data-act="close">돌아가기</button></div>')
}
function start(){
  if(game.picks.length<2){
    if(!game.picks.length){toast('선수를 고르고 오른쪽에서 베팅 칩을 올리세요.');return}
    putChip(game.focused);return
  }
  game.mode='fight';game.ticket=L.create(game.picks,game.levels,game.s.limit);
  game.focused=game.picks[0];game.hover=null;game.lines=[];hold=0;last=performance.now();
  log('crest','개전',game.picks.map(i=>W()[i].name).join(' · '),'');
  renderAll();tone(135,.8,.17,54);chime(3);
}
function onEvent(e){
  const g=game,a=W()[e.id],b=W()[e.target],backed=count(e.id);
  const payouts=L.apply(g.ticket,e,W());
  if(!skip)D.event(g.s,e);
  const wasShort=g.wallet<cost();
  if(e.type==='hit'){
    if(!skip&&g.s.time-g.first>.06){
      tone(e.crit?220:142,.12,.048,39,'triangle');
      if(e.skill)tone(650,.1,.012,113,'sawtooth');
      g.first=g.s.time
    }
  }else if(e.type==='skill'){
    if(backed)log(arms[a.kind],a.name,a.skill,'스킬');
    tone(208,.19,.018,460);
  }else if(e.type==='parry'){
    tone(1200,.18,.035,1800,'sine');
  }else if(e.type==='trait'){
    if(!skip)D.pop(a,a.trait,'#87ffef',14,-15);
    if(backed)log('star',a.name,a.trait,'특성');
  }else if(e.type==='kill'){
    log('duo',a.name+'의 처치',b.name+' 탈락',a.kills+'킬');
    tone(105,.33,.11,36,'triangle');
  }
  for(const p of payouts){
    g.wallet+=p.amount;g.earned+=p.amount;
    if(!skip){
      const trigger=p.relics.map(i=>L.relics[i].name).join(' · ');
      log(p.relics.length?perks[p.relics[0]]:'coins',W()[p.id].name+' '+p.text,trigger,'+'+p.amount+'G');
      D.earn(W()[p.id],p);tone(p.amount>=6?1100:840,.155,.029,1200,'sine');
      if(p.amount>5)chime(2);
    }
  }
  if(wasShort&&g.wallet>=cost()&&!skip)supply();
  if(e.type==='kill'&&!skip){
    const r=L.report(g.ticket,W());
    if(r.bonus>0&&r.combo!==g.announcement){
      log('crown','족보',r.combo,(g.s.done?'확정':'현재')+' +'+r.bonus+'G');
      g.announcement=r.combo
    }else if(!r.bonus)g.announcement='';
  }
}
function choose(key){
  const g=game;
  if(g.mode!=='fight'){toast('전투가 시작되면 보급품을 던질 수 있어요.');return}
  if(g.drop||g.throws>=2||g.wallet<cost())return;
  g.chosen=g.chosen===key?null:key;g.aim=F.aim(g.s,450,270);
  supply();action();beep()
}
function cancelAim(){
  drag=null;game.chosen=null;supply();action()
}
function fire(){
  const g=game;if(g.mode!=='fight'||!g.chosen||g.drop||modal)return;
  g.drop=F.launch(g.s,g.aim,g.chosen,cost());g.wallet-=cost();g.spent+=g.drop.cost;g.throws++;g.chosen=null;
  tone(330,.35,.065,860);supply();updateHeader();action()
}
function updateDrop(dt){
  const g=game,d=g.drop;
  if(!d)return;
  const out=F.tick(g.s,d,dt);
  if(!out)return;
  const label=good(d.item).n, actor=W()[out.id];
  if(actor&&C.equip(g.s,out.id,d.item)){
    const theft=out.stolen||!count(out.id);
    log(d.item,actor.name,label+' 획득',theft?'가로채기':'장착');
    if(!skip){
      D.pop(actor,label+' 획득','#9df7ff',17,-20);chime(3);
      toast((actor.id+1)+'번 '+actor.name+' · '+label+(theft?' 가로채기!':' 획득!'));
    }
  }else{
    log(d.item,'보급 실패',label+' 미획득');
    if(!skip)toast('보급품을 가져간 선수가 없어요.');
  }
  g.drop=null;if(!skip)supply();
}
function step(){
  const g=game;
  updateDrop(1/60);
  const evs=C.step(g.s,1/60);
  for(const e of evs)onEvent(e);
  if(!skip)D.advance(1/60);
  if(g.s.done)finish();
}
function skipToEnd(){
  if(game.mode!=='fight')return;
  skip=true;while(!game.s.done)step();skip=false;
}
function finish(){
  const g=game,s=g.s;
  const report=L.report(g.ticket,W());
  g.earned=report.total;
  g.wallet+=report.bonus;g.mode='result';g.drop=null;g.chosen=null;g.report=report;
  drag=null;g.wait=skip?0:.65;
  $('toast').className='';
  log('crown','정산',report.combo,'+'+report.bonus+'G');
  renderAll();D.draw(g,simClock)
}
function results(){
  const g=game,s=g.s,r=g.report,d=due();
  const pay=g.day%4===0,fail=pay&&g.wallet<d,end=fail||g.day===20;
  const survivors=W().filter(f=>f.alive).map(f=>'<div class="pair">'+face(f)+'<div><b>'+f.name+' · '+f.job+'</b><br><small>'+f.hp+' → <strong>'+Math.min(f.maxHp,f.hp+Math.round(f.maxHp*.3))+' HP</strong></small></div></div>').join('');
  const summary=r.rows.map(row=>{
    const f=W()[row.id];
    return [arms[f.kind],f.name+' ×'+row.chips,f.kills+'킬 '+f.assists+'도움 · '+f.hits+'명중 '+f.parries+'패링 · '+row.name,'+'+row.paid+'G'];
  });
  const bill=pay?(fail?'<b class="rose">상환 실패 · '+money(d-g.wallet)+' 부족</b>':'상환 후 잔액 <strong>'+money(g.wallet-d)+'</strong>'):'상환까지 '+(4-g.day%4)+'경기 · '+(d>g.wallet?money(d-g.wallet)+' 부족':'목표 달성');
  const best=g.ticket.best;
  open('result',title('crown',g.day+'일차 결산'+(end?' · '+(fail?'파산':'전액 상환 성공'):' '),false)+
    '<h3>생존자 '+s.remaining+'명'+(end?'':' · 내일의 출전 체력')+'</h3><div class="survivors">'+survivors+'</div>'+
    '<h3>지목한 선수의 행동 수입</h3>'+table(summary)+
    '<div class="result"><span class="sub">'+(r.bonus?'족보 · '+r.combo:'추가 족보 없음')+'</span><br>'+r.paid+'G + '+r.bonus+'G = <strong>'+money(r.total)+'</strong></div>'+
    (best?'<p>최고 수당　'+W()[best.id].name+' '+best.text+' '+best.relics.map(i=>L.relics[i].name).join(' · ')+'　<strong>+'+best.amount+'G</strong></p>':'')+
    '<p>보급 지출 '+g.spent+'G　·　현재 '+money(g.wallet)+' / 상환금 '+money(d)+'</p><h3>'+bill+'</h3>'+
    '<div class="group"><button data-act="stats">전체 기록</button><button class="gold big" data-act="'+(end?'again':'next')+'">'+(end?'새 도전':(pay?'상환하고 ':'')+'다음 날로')+'</button></div>');
  chime(fail?1:4)
}
function stats(){
  const sorted=W().slice().sort((a,b)=>a.rank-b.rank||b.kills-a.kills);
  open('stats',title('scroll',game.day+'일차 전체 기록',false)+table(sorted.map(f=>[arms[f.kind],f.name,f.job+' · '+f.kills+'킬 '+f.assists+'도움 · '+f.hits+'명중 '+f.parries+'패링 '+f.dodges+'회피',f.alive?'생존':f.rank+'위']))+'<div class="group"><button data-act="back">결산으로</button></div>')
}
function next(){
  if(game.day%4===0)game.wallet-=due();
  newDay(game)
}
function go(){
  if(game.mode==='bet'){start();return}
  if(game.mode!=='fight')return;
  if(game.chosen)cancelAim();
  else if(game.picks.every(id=>!W()[id].alive)||game.throws>=2||game.wallet<cost())skipToEnd();
  else choose('potion')
}
function pos(e){
  const r=cv.getBoundingClientRect();return {x:(e.clientX-r.left)*900/r.width,y:(e.clientY-r.top)*540/r.height-D.offset}
}
function within(p){return p.x>=0&&p.x<=900&&p.y>=-D.offset&&p.y<540-D.offset}
function under(p){
  const f=W().filter(a=>a.alive).sort((a,b)=>b.y-a.y).find(f=>Math.abs(f.x-p.x)<41&&p.y>=f.y-97&&p.y<=f.y+16);
  return f?.id??null
}
function moveAim(p){game.aim=F.aim(game.s,p.x,p.y)}
document.addEventListener('pointerdown',e=>{
  context();
  if(modal||game.mode==='result')return;
  if(e.button===2){if(game.chosen)cancelAim();return}
  if(e.button!==0)return;
  const item=e.target.closest('[data-item]');
  if(item&&!item.disabled){
    choose(item.dataset.item);if(game.chosen)drag=e.pointerId;return
  }
  if(e.target!==cv)return;
  const p=pos(e);
  if(game.chosen){drag=e.pointerId;moveAim(p)}
  else{const id=under(p);if(id!==null)focus(id)}
});
document.addEventListener('pointermove',e=>{
  if(modal)return;
  const p=pos(e);
  if(game.chosen){if(within(p))moveAim(p);return}
  game.hover=e.target===cv?under(p):null
});
document.addEventListener('pointerup',e=>{
  if(e.pointerId!==drag)return;
  drag=null;
  const p=pos(e);
  if(!modal&&game.chosen&&within(p)){moveAim(p);fire()}
});
document.addEventListener('pointercancel',()=>drag=null);
$('arena').oncontextmenu=e=>e.preventDefault();
const actions={
  close,back:results,again:()=>newDay(),next,stats,
  reset:()=>open('reset',title('helm','처음부터 시작할까요?')+'<p>진행 중인 경기와 골드가 초기화됩니다.</p><div class="group"><button data-act="close">돌아가기</button><button data-act="again" class="gold big">새 도전</button></div>'),
  go,compare:comparison,book,passives:traits,place:()=>putChip(game.focused),clear:()=>{game.picks=[];renderAll()},
  help:()=>menu(false),pause:()=>menu(true),sound:()=>{sound=!sound;html($('sound'),I(sound?'sound':'mute'));beep()},
  speed:()=>{game.speed=game.speed===1?2:game.speed===2?4:1;updateHeader();beep()}
};
document.addEventListener('click',e=>{
  if(e.target===$('overlay')&&!['stats','result'].includes(modal)){close();return}
  const b=e.target.closest('button');if(!b||b.disabled)return;
  if(game.mode==='result'&&!modal)return;
  if(modal&&!$('dialog').contains(b))return;
  const data=b.dataset;
  if(data.pick!==undefined){focus(+data.pick);return}
  if(data.compare!==undefined){close();focus(+data.compare);return}
  if(data.slot!==undefined){
    const i=+data.slot,id=game.picks[i];
    if(game.mode==='fight')focus(id);
    else if(id===undefined)putChip(game.focused);
    else{game.picks.splice(i,1);beep();renderAll()}
    return
  }
  const act=actions[data.act||b.id];if(act)act()
});
addEventListener('keydown',e=>{
  if(e.repeat||game.mode==='result')return;
  context();
  if(modal){if(e.key==='Escape')close();return}
  if(e.key==='Escape')game.chosen?cancelAim():menu(true);
  if(e.code==='Space'){e.preventDefault();game.mode==='bet'?start():menu(true)}
  if(game.mode==='fight'&&/^([123])$/.test(e.key))choose(goods[+e.key-1].k);
  if(game.mode==='bet'&&/^[1-8]$/.test(e.key))focus(+e.key-1)
});
document.addEventListener('visibilitychange',()=>{if(document.hidden&&game.mode==='fight'&&!modal)menu(true)});
function frame(t){
  const dt=Math.min(.075,(t-last)/1000)||0;last=t;
  if(!modal){
    simClock+=dt;
    if(game.mode==='fight'){
      hold+=dt*(game.chosen ? .14 : game.speed);
      while(hold>=1/60&&game.mode==='fight'){step();hold-=1/60}
      uiAge+=dt;
      if(uiAge>.12){uiAge=0;updateHeader();roster();details();displayChips();action()}
    }
    if(game.mode==='result'){
      game.wait-=dt;if(game.wait<=0)results();
    }else D.draw(game,simClock);
  }
  requestAnimationFrame(frame);
}
$('items').innerHTML=goods.map((k,i)=>'<button class="item" data-item="'+k.k+'"><em>'+(i+1)+'</em>'+I(k.k)+'<b>'+k.n+'</b><small>'+k.d+'</small></button>').join('');
hydrate();newDay();requestAnimationFrame(frame)
})();
