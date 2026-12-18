(() => {
  'use strict';
  const $=id=>document.getElementById(id);
  const pic=(key,n=26)=>'<i data-icon="'+key+'" data-size="'+n+'"></i>';
  const num=n=>n.toLocaleString('ko-KR');
  function paint(target){
    for(const i of target.querySelectorAll('i[data-icon]')){
      const n=+i.dataset.size||28;
      const canvas=document.createElement('canvas');
      canvas.width=canvas.height=n;
      icon(canvas.getContext('2d'),i.dataset.icon,n/2,n/2,n);
      i.replaceWith(canvas);
    }
  }
  function html(id,content){
    const el=$(id);
    if(el._content===content)return;
    el._content=el.innerHTML=content;paint(el);
  }
  let scale;
  function resize(){
    scale=Math.min(innerWidth/1460,innerHeight/960);
    $('game').style.setProperty('--scale',scale);
  }
  resize();addEventListener('resize',resize);
  paint($('game'));
  const clamp=(v,a,b)=>Math.min(Math.max(v,a),b);
  let ac,sound=true;
  function unlock(){
    try{
      if(!sound)return;
      if(!ac)ac=new AudioContext();
      if(ac.state==='suspended')ac.resume();
    }catch{}
  }
  function tone(hz,len=.09,vol=.035,delay=0,wave='sine'){
    if(!ac||!sound||ac.state!=='running')return;
    const g=ac.createGain(),o=ac.createOscillator(),t=ac.currentTime+delay;
    o.type=wave;o.frequency.value=hz;
    g.gain.setValueAtTime(.0001,t);g.gain.exponentialRampToValueAtTime(vol,t+.006);
    g.gain.exponentialRampToValueAtTime(.0001,t+len);
    o.connect(g);g.connect(ac.destination);o.start(t);o.stop(t+len+.01);
  }
  function chord(notes){notes.forEach((n,i)=>tone(n,.23,.05,i*.066,'triangle'))}
  function save(){
    try{localStorage.setItem('dragon-tower-v1',JSON.stringify({best,cleared,sound}))}catch{}
  }
  let best=0,cleared=0;
  try{
    const data=JSON.parse(localStorage.getItem('dragon-tower-v1')||'{}');
    best=Number(data.best)||0;cleared=Number(data.cleared)||0;sound=data.sound!==false;
  }catch{}
  const pins=new Pins(), board=new Board($('board'),pins),tower=new Tower();
  const towerCtx=$('tower').getContext('2d'), knightCtx=$('portrait').getContext('2d');
  const {masteries,upgrades,relics,pinInfo}=Rules;
  let train,hero,run,speed=1,mode='',clock=0,noticeTimer,wind,settle,power=1,retire=0;
  const strengths=[.68,1,1.38];
  function inform(msg){
    clearTimeout(noticeTimer);
    $('notice').textContent=msg;
    $('notice').classList.add('show');
    noticeTimer=setTimeout(()=>$('notice').classList.remove('show'),2050);
  }
  function startGame(){
    run={gold:100+10*Math.min(10,cleared/5),years:30,num:0,record:0,boss:0,loot:0,
         boosts:Object.fromEntries(Object.keys(upgrades).map(k=>[k,0])),items:{}};
    pins.pegs=new Pins().pegs;
    tower.reset();tower.endless=false;
    retire=0;board.angle=-.45;board.power=1;power=1;
    mode='';$('shade').hidden=true;$('editor').hidden=true;$('notice').classList.remove('show');
    newCandidate();
  }
  function newCandidate(){
    board.clear();pins.reset();
    train=new Training(run.num+1,run.boosts);
    if(run.items.crown)train.crowns=1;
    settle=0;wind=false;
    refreshStats();
  }
  function fresh(){return train.remaining===train.maxShots}
  function ready(){return train.remaining>0&&!pins.balls.length&&!settle&&(run.years>0||!fresh())}
  function launch(){
    if(mode||board.edit||!ready())return;
    const balls=(1+run.boosts.twin)*(train.remaining===1&&run.items.fang?2:1);
    if(!pins.shoot(board.angle,board.power,balls))return;
    if(fresh()){run.num++;if(!tower.endless)run.years--}
    train.remaining--;train.beginShot();wind=!!run.items.wing;
    board.popup=null;board.flash=.28;
    $('hint').hidden=true;
    tone(170,.19,.08,0,'triangle');tone(360,.14,.04,.04);
    status();
  }
  function refreshStats(){
    hero=train.result();tower.preview=hero;
    const role=!train.remaining&&!pins.balls.length?'출격 대기':fresh()&&run.years<=0?'수명 소진':'육성 중';
    html('trainee','제'+train.id+'용사 · '+role);
    html('bio','<strong><b>Lv.'+hero.lv+'</b>'+hero.name+'</strong>'+
         '<div class="xp"><div style="width:'+train.xp%10*10+'%"></div><span>EXP '+train.xp%10+' / 10</span></div>');
    html('stats',[['heart','체력',hero.hp],['sword','공격력',hero.atk],['guard','방어력',hero.def]].map(([k,label,n])=>
      '<div title="'+label+'">'+pic(k,24)+'<em>'+num(n)+'</em></div>').join(''));
    html('skills',masteries.map(k=>{
      const next=[3,7,14].find(n=>n>train[k]);
      return '<div title="'+Rules.pins[k][0]+' 숙련도 3, 7, 14에 진화">'+pic(k,22)+'<em style="color:'+Rules.pins[k][1]+'">'+train[k]+
        (next?'<small> / '+next+'</small>':'')+'</em></div>';
    }).join(''));
    status();
  }
  function status(){
    html('years',tower.endless?'무한':run.years+'년');
    html('gold',num(run.gold));
    html('best',best?best+'층':'-');
    html('audio',pic(sound?'sound':'mute',24));
    const balls=Array.from({length:train.maxShots},(_,i)=>i<train.remaining?pic('orb',22):'<span class="empty"></span>').join('');
    html('shots','<span>남은 발사</span>'+balls+'<b>'+train.remaining+'/'+train.maxShots+'</b>');
    const strength=run.items.lung?'<button id="power" title="클릭 또는 위아래 키로 발사 힘 조절">힘 '+['약','중','강'][power]+'</button>':'';
    let hint='조준 후 클릭하여 발사';
    if(run.boosts.twin)hint='발사당 '+(run.boosts.twin+1)+'구';
    if(run.items.fang&&train.remaining===1)hint='마지막 발사 · 구슬 2배';
    if(!ready())hint='수명 소진 · 등반 중';
    if(!train.remaining)hint=settle?'육성 완료!':'앞 용사 전투 후 자동 출격';
    if(run.items.lung&&hint==='조준 후 클릭하여 발사')hint='클릭으로 발사';
    html('aim',board.edit?'교체할 핀 두 개를 선택':pins.balls.length?
      (wind?'← → 바람 사용 가능':train.hits+'회 적중 · 경험치 '+train.shotXP+' ×'+train.mult):hint+(ready()?strength:''));
    showStores();
    const next=tower.active?5*Math.ceil(tower.floor/5):5;
    html('nextBoss','<b>'+next+'층 보스</b>　·　이번 도전 최고 '+(run.record?run.record+'층':'-'));
    const h=tower.hero;
    html('towerHead',tower.active?'<span>Lv.'+h.lv+' '+h.name+'</span><b>'+tower.floor+'층</b>':
      (tower.endless?'<b>무한 모드</b>':'<span>목표</span><b>100층</b>'));
    if(tower.phase==='win')html('report',pic('trophy',24)+'100층 정복!　'+pic('coin',22)+'<b>+'+num(run.loot)+'</b>');
    else if(tower.active)html('report',pic('heart',22)+h.hp+' / '+h.maxHp+'　'+pic('coin',23)+'<b>+'+num(run.loot)+'</b>　'+
      (tower.enemy.boss?'<b>보스</b>':'')+tower.enemy.name);
    else if(run.last)html('report',run.last);
    else html('report',pic('sword',24)+'구슬을 '+train.maxShots+'번 발사하면 자동으로 출격해');
  }
  pins.onEvent=(type,d)=>{
    if(type==='peg'){
      const p=d.peg,old=hero;
      const gain=train.touch(p);
      const detail={split:'분열!',star:'+'+gain+' EXP',refresh:'핀 복구',crown:'각성!',basic:'+'+gain};
      board.impact(p,detail[p.type]||Rules.pins[p.type][0]+' +'+p.level);
      refreshStats();
      if(hero.name!==old.name){
        board.announce(hero.name+' 진화!', '#ffdc72');
        chord([392,494,587,784]);
      }else{
        const n=[440,494,554,660,740,880,988,1108][(train.hits-1)%8];
        tone(n,p.type==='basic'?.13:.24,.038);
      }
    }else if(type==='exit'){
      board.exit(d);train.mult=Math.max(train.mult,d.mult);
      tone(330*Math.sqrt(d.mult),.2,.045);
      status();
    }else if(type==='end'){
      const bonus=train.finishShot();
      refreshStats();
      const outcome='경험치 ×'+train.mult+'  +'+(train.shotXP+bonus);
      if(train.remaining){
        board.announce(outcome, '#99ffff');
      }else{
        settle=1.05;
        board.announce('Lv.'+hero.lv+'  '+hero.name+'  ·  '+outcome);
        chord([523,659,784,1047]);
      }
      status();
    }
  };
  function deploy(){
    run.loot=run.items.gem?50:0;run.gold+=run.loot;
    tower.start(hero);
    pins.shiftBasics();
    newCandidate();
  }
  tower.onEvent=(type,d)=>{
    const f=d.floor;
    if(type==='climb'){
      run.record=Math.max(f,run.record);
      if(f>best){best=f;save()}
    }
    if(type==='hit'){
      tone(d.hero?108:198,.09,.024,0,'triangle');
    }
    if(type==='kill'){
      const reward=Math.round((10+Math.floor(f*.12)+(d.boss?25:0))*(1+run.boosts.income*.25));
      run.gold+=reward;run.loot+=reward;
      if(d.boss&&f>run.boss){
        run.boss=f;
        if(!tower.endless)run.years+=3;
        const unlocked=Object.values(relics).find(item=>item[4]===f&&f>cleared);
        if(f>cleared){cleared=f;save()}
        inform(f+'층 보스 격파!'+(!tower.endless?'  수명 +3년':'')+(unlocked?'  ·  '+unlocked[1]+' 해금':''));
        chord([523,659,784,988]);
      }else tone(988,.12,.025);
    }
    if(type==='death'){
      const h=tower.hero;
      run.last='제'+h.id+'용사 · '+h.name+'　'+f+'층에서 전사　'+pic('coin',22)+'<b>+'+num(run.loot)+'</b>';
      retire=1.15;chord([330,277,196]);
    }
    if(type==='win')endGame(true);
    status();
  };
  function update(dt){
    clock+=dt;
    board.tick(dt);
    if(board.edit)return;
    if(settle>0){
      settle=Math.max(0,settle-dt);
      if(!settle)status();
    }
    if(retire>0){
      retire=Math.max(0,retire-dt);
      if(!retire)tower.reset();
    }
    pins.update(dt);
    tower.update(dt);
    if(mode)return;
    if(!tower.active&&!retire){
      if(!pins.balls.length&&!train.remaining&&!settle)deploy();
      else if(fresh()&&run.years<=0&&!tower.endless)endGame(false);
    }
  }

  function modal(name,title,symbol,content,width=680,close=true){
    mode=name;
    $('hint').hidden=true;
    $('modal').style.setProperty('--w',width+'px');
    html('modal','<div class="line"><h2>'+pic(symbol,36)+title+'</h2>'+
       (close?'<button id="close" class="close" aria-label="닫기">×</button>':'')+'</div>'+content);
    $('shade').hidden=false;
  }
  function closeModal(){
    if(['loss','win'].includes(mode))return;
    $('shade').hidden=true;mode='';
  }
  function endGame(win){
    $('notice').classList.remove('show');
    const action=win?'<button id="endless" class="primary">무한 모드</button>':'';
    modal(win?'win':'loss',win?'100층 정복!':'용의 수명이 다했어',win?'crown':'time',
      '<p>출격한 용사 <b>'+run.num+'명</b>　최고 도달 <b>'+run.record+'층</b>　보스 <b>'+run.boss/5+'마리</b></p>'+
      '<p>'+(win?'불멸의 보석을 손에 넣었어. 무한 모드에서는 수명 제한 없이 계속 올라갈 수 있어.':'새로 도전해도 최고 기록과 해금한 유물은 남아.')+'</p>'+
      '<div class="foot"><button id="restart">새 도전</button>'+action+'</div>',610,false);
  }
  function pause(){
    modal('pause','일시 정지','pause',
      '<p>육성을 시작한 용사 <b>'+run.num+'명</b>　이번 도전 최고 <b>'+run.record+'층</b></p>'+
      '<p>5층마다 보스가 기다려. 각 층 보스를 처음 쓰러뜨리면 수명이 3년씩 늘어나.</p>'+
      '<p>창을 닫으면 이번 도전은 끝나. 최고 기록과 유물 해금은 이 브라우저에 남아.</p>'+
      '<div class="foot"><button id="askRestart">새 도전</button><button id="resume" class="primary">계속하기</button></div>',560);
  }
  function help(){
    modal('help','용의 파친코','crest',
     '<p>탑에는 인간만 들어갈 수 있어. 용의 힘으로 인간을 키워 <b>100층의 보물</b>을 가져오자!</p>'+
     '<h3>'+pic('orb')+'조준하고 세 번 발사</h3>'+
     '<p>파친코 판에서 원하는 방향을 클릭해. 방향키로 미세 조준하고 스페이스로 발사해도 돼. 일반 핀은 맞으면 사라져. 아래쪽 칸의 배율만큼 이번 발사 경험치가 늘어나. 공이 여러 개면 가장 높은 배율을 적용해.</p>'+
     '<h3>'+pic('star')+'레벨과 직업</h3>'+
     '<p>경험치 10마다 레벨업! 가장 높은 숙련도가 <b>3 · 7 · 14</b>가 되면 진화해. 검술은 공격 속도, 화염은 공격력과 치명타, 수호는 체력과 방어력을 높여. 검술과 화염을 모두 3 이상 쌓으면 마법검사로 진화할 수 있어.</p>'+
     '<h3>'+pic('tower')+'탑을 오르는 동안 다음 용사 준비</h3>'+
     '<p>마지막 발사 후 자동 출격해. 전투 중에는 한 명까지 미리 키울 수 있어. 용사 한 명당 수명 1년을 쓰고, <b>5층마다 보스를 처음 잡으면 3년</b>을 돌려받아.</p>'+
     '<h3>'+pic('hammer')+'핀 배치와 강화</h3>'+
     '<p>첫 발사 전에 왼쪽에서 강화하고 오른쪽에서 유물을 사. 핀 배치 중에는 두 핀을 눌러 교환해. 새 용사가 오면 일반 핀만 조금 움직여.</p>'+
     '<div class="foot"><button class="primary" id="resume">알겠어</button></div>',764);
  }
  function cost(key,isRelic){
    return isRelic?relics[key][3]:Math.round(upgrades[key][3]*Math.pow(2.5,run.boosts[key]));
  }
  function showStores(){
    html('shopState',fresh()?'골드로 구매':'강화 대기');
    $('edit').disabled=!fresh();
    html('edit',pic('target',28)+(fresh()?'핀 배치 · 강화':'다음 용사부터 배치 가능'));
    html('numberOwned','보유 '+Object.keys(run.items).length+' / '+Object.keys(relics).length);
    for(const [isRelic,group] of [[false,upgrades],[true,relics]]){
      let items='';
      for(const [k,[symbol,label,desc,,limit]] of Object.entries(group)){
        const owned=isRelic?!!run.items[k]:run.boosts[k]>=limit;
        const locked=isRelic&&limit>cleared;
        const price=cost(k,isRelic);
        const disabled=price>run.gold||(!fresh()&&k!=='life')||board.edit;
        const payment=owned?'<span class="owned">'+(isRelic?'보유 중':'최대')+'</span>':
          locked?limit+'층 격파':'<button aria-label="'+label+' 구매 '+price+'골드" data-buy="'+k+'" '+
            (disabled?'disabled':'class="primary"')+'>'+pic('coin',18)+num(price)+'</button>';
        const line='<div class="value">'+payment+'</div>';
        if(isRelic){
          items+='<div class="stock '+(owned?'active':locked?'locked':'')+'">'+pic(symbol,42)+
            '<div class="body"><div class="line"><div class="name">'+label+'</div>'+line+
            '</div><div class="desc">'+desc+'</div></div></div>';
        }else{
          const levels=Array.from({length:limit},(_,i)=>'<i class="'+(i<run.boosts[k]?'full':'')+'"></i>').join('');
          items+='<div class="stock" data-info="'+k+'">'+pic(symbol,28)+
            '<div class="name">'+label+'<div class="level">'+levels+'</div></div>'+line+'</div>';
        }
      }
      html(isRelic?'relics':'upgrades',items);
    }
  }
  function buy(k){
    if(board.edit)return;
    const isRelic=k in relics;
    const price=cost(k,isRelic);
    if(run.gold<price||(!fresh()&&k!=='life'))return;
    if(isRelic){
      if(run.items[k]||cleared<relics[k][4])return;
      run.items[k]=true;
    }else{
      if(run.boosts[k]>=upgrades[k][4])return;
      run.boosts[k]++;
      if(k==='life')run.years+=4;
    }
    run.gold-=price;
    if(fresh())newCandidate();
    $('hint').hidden=true;
    chord([660,988]);refreshStats();
  }
  function setEdit(active){
    if(active&&!fresh())return inform('핀은 새 용사의 첫 발사 전에 배치할 수 있어');
    board.edit=active;
    board.selected=null;
    $('hint').hidden=true;
    $('editor').hidden=!active;
    if(active)panel();
    status();
  }
  function enhancePrice(p){return Math.floor(Rules.pins[p.type][3]*p.level*.9)}
  function canUpgrade(p){return !['refresh','crown','basic'].includes(p.type)&&p.level<3}
  function panel(){
    const p=board.selected;
    let title='핀 선택',tip='가운데 판에서 핀 두 개를 눌러 자리를 바꿔. 일반 핀을 선택하면 새 기물을 설치할 수 있어.';
    if(p){
      title=pic(p.type==='basic'?'orb':p.type,28)+Rules.pins[p.type][0]+' 핀'+(p.type==='basic'?'':' Lv.'+p.level);
      const desc=p.type==='basic'?'적중 시 경험치 +'+(1+run.boosts.learn):pinInfo(p);
      tip=desc+'<br>다른 핀을 선택해 자리를 바꾸거나 한 번 더 눌러 취소해.';
    }
    const price=p&&enhancePrice(p);
    const up=p&&canUpgrade(p)?'<button id="upgrade" '+(price>run.gold?'disabled':'class="primary"')+'>강화 '+pic('coin',22)+price+'</button>':'';
    const items=Object.entries(Rules.pins).filter(([k])=>k!=='basic').map(([k,[name,,,cost]])=>
      '<button data-install="'+k+'" title="'+pinInfo({type:k,level:1})+'" '+(!p||p.type!=='basic'||run.gold<cost?'disabled':'')+'>'+
      pic(k,22)+name+'<b>'+cost+'G</b></button>').join('');
    html('editor','<div class="line"><h2>'+pic('hammer')+'핀 배치</h2><b class="pair">'+pic('coin',23)+num(run.gold)+'</b></div><hr>'+
      '<div class="line" style="height:50px"><h3 class="pair">'+title+'</h3>'+up+'</div><p>'+tip+'</p>'+
      '<h3>기물 구매</h3><div class="items">'+items+'</div><small>배치 중에는 전투가 잠시 멈춰.</small>'+
      '<button id="finish" class="primary">배치 완료</button>');
  }
  function selectPin(p){
    const q=board.selected;
    if(!q||!p||q===p)board.selected=p===q?null:p;
    else{
      [q.type,p.type]=[p.type,q.type];[q.level,p.level]=[p.level,q.level];
      board.selected=null;
      tone(565);board.impact(p,'교체!');
    }
    panel();
  }
  function install(k){
    const p=board.selected;
    if(!p||!board.edit)return;
    const cost=k?Rules.pins[k][3]:enhancePrice(p);
    if(cost>run.gold||(k?p.type!=='basic':!canUpgrade(p)))return;
    if(k)p.type=k;
    else p.level++;
    run.gold-=cost;
    chord([494,740]);board.impact(p,k?'설치!':'강화!');panel();status();
  }

  function changePower(delta){
    if(!run.items.lung||!ready()||board.edit)return;
    power=(power+delta+3)%3;board.power=strengths[power];status();tone(400+power*120);
  }
  function point(e){
    const r=$('board').getBoundingClientRect();
    const x=(e.clientX-r.left)*760/r.width,y=(e.clientY-r.top)*566/r.height;
    return {x,y};
  }
  function aim(e){
    if(mode)return;
    const {x,y}=point(e);
    const p=pins.pegs.find(p=>Math.hypot(x-p.x,y-p.y)<Math.max(p.r+5,16));
    board.hover=p;
    if(ready()&&!board.edit)board.angle=clamp(Math.atan2(x-380,Math.max(y-77,3)),-1.5,1.5);
    const hint=$('hint');
    hint.hidden=!p||pins.balls.length>0||(p.type==='basic'&&!board.edit);
    if(!hint.hidden){
      const [name,col]=Rules.pins[p.type];
      hint.style.left=clamp(x-110,10,465)+$('altar').offsetLeft+'px';
      hint.style.top=(y+$('altar').offsetTop-5)+'px';
      const desc=p.type==='basic'?'적중 시 경험치 +'+(1+run.boosts.learn):pinInfo(p);
      html('hint','<b style="color:'+col+'">'+name+'</b>'+desc);
    }
  }
  $('upgrades').addEventListener('pointermove',e=>{
    const row=e.target.closest('[data-info]');
    if(!row||mode||board.edit)return;
    const k=row.dataset.info;
    const [,name,desc,,limit]=upgrades[k];
    const hint=$('hint');
    hint.hidden=false;
    hint.style.left='24px';
    hint.style.top=Math.round((row.getBoundingClientRect().top-$('game').getBoundingClientRect().top)/scale-58)+'px';
    html('hint','<b class="gold">'+name+' Lv.'+run.boosts[k]+'/'+limit+'</b>'+desc);
  });
  $('upgrades').addEventListener('pointerleave',()=>$('hint').hidden=true);
  const target=$('board');
  let press=null;
  target.addEventListener('pointermove',aim);
  target.addEventListener('pointerleave',()=>{$('hint').hidden=true;board.hover=null});
  target.addEventListener('pointerdown',e=>{
    if(mode||e.button!==0)return;
    unlock();aim(e);press=e.pointerId;target.setPointerCapture(press);
  });
  target.addEventListener('pointercancel',()=>press=null);
  target.addEventListener('pointerup',e=>{
    if(mode||e.pointerId!==press)return;
    press=null;
    const p=point(e);
    if(p.x<0||p.x>760||p.y<0||p.y>566)return;
    aim(e);$('hint').hidden=true;
    if(board.edit)selectPin(board.hover);
    else launch();
  });
  document.addEventListener('click',e=>{
    if(e.target===$('shade')){closeModal();return}
    const btn=e.target.closest('button');
    if(!btn||btn.disabled||mode&&!$('modal').contains(btn))return;
    unlock();tone(520,.07,.02);
    if(btn.dataset.buy)return buy(btn.dataset.buy);
    if(btn.dataset.install)return install(btn.dataset.install);
    switch(btn.id){
      case 'pause':case 'cancelRestart':pause();break;
      case 'help':help();break;
      case 'audio':sound=!sound;unlock();tone(740);save();status();break;
      case 'speed':speed=speed===1?2:speed===2?3:1;btn.querySelector('span').textContent=speed+'x';break;
      case 'power':changePower(1);break;
      case 'upgrade':install();break;
      case 'edit':case 'finish':setEdit(!board.edit);break;
      case 'resume':case 'close':closeModal();break;
      case 'askRestart':
        modal('confirm','새 도전을 시작할까?','time',
          '<p>현재 골드와 강화는 초기화돼. 최고 기록과 해금한 유물은 남아.</p>'+
          '<div class="foot"><button id="cancelRestart">취소</button><button class="primary" id="restart">새 도전</button></div>',530);
        break;
      case 'restart':startGame();break;
      case 'endless':
        mode='';$('shade').hidden=true;tower.endless=true;run.years=Infinity;tower.resume();status();break;
    }
  });
  addEventListener('keydown',e=>{
    if(e.ctrlKey||e.altKey||e.metaKey)return;
    if(e.key==='Escape'){
      e.preventDefault();
      if(mode)closeModal();
      else if(board.edit)setEdit(false);
      else pause();
      return;
    }
    if(mode||board.edit)return;
    if(!['Space','ArrowLeft','ArrowRight','ArrowUp','ArrowDown'].includes(e.code))return;
    e.preventDefault();unlock();
    if(e.code==='Space'){if(!e.repeat)launch();return}
    let sign=e.code==='ArrowLeft'||e.code==='ArrowDown'?-1:1;
    if(e.code==='ArrowUp'||e.code==='ArrowDown'){
      if(!e.repeat)changePower(sign);
    }else if(wind&&pins.balls.length){
      pins.balls.forEach(b=>b.vx+=sign*325);
      wind=false;tone(770);status();
    }else if(ready())board.angle=clamp(board.angle+sign*(e.shiftKey?.004:.025),-1.5,1.5);
  });
  let last=0;
  function frame(now){
    const dt=clamp((now-last)/1000,0,.08);last=now;
    if(!mode&&!document.hidden){
      update(dt*speed);
      board.draw(ready()&&!board.edit,clock,run.items.eye?2:0);
      if(!board.edit)tower.draw(towerCtx);
      knightCtx.clearRect(0,0,86,96);
      drawKnight(knightCtx,40,82,1.22,hero,clock);
    }
    requestAnimationFrame(frame);
  }
  startGame();
  requestAnimationFrame(frame);
})();
