// A trainee only changes while the launcher is running. The tower receives a snapshot.
(() => {
  'use strict';
  const pins = {
    sword: ['검술', '#71dfff', '검술 숙련도', 45],
    fire: ['화염', '#ff8453', '화염 숙련도', 45],
    guard: ['수호', '#799bff', '수호 숙련도', 45],
    star: ['별빛', '#ffcf47', '추가 경험치', 75],
    split: ['분열', '#ce97ff', '구슬 복제', 135],
    refresh: ['재생', '#58f2a1', '일반 핀 복구', 80],
    crown: ['각성', '#ffb62b', '진화 단계 상승', 175],
    basic: ['경험', '#a0caff', '경험치', 0],
  };
  const jobs = {
    sword:['평민','검사','검성','검신'],
    fire:['평민','마법사','대마법사','화염술사'],
    guard:['평민','기사','성기사','수호신'],
    arcane:['평민','마법검사','마검사','마검의 주인'],
    rookie:['평민']
  };
  const masteries=['sword','fire','guard'];
  function pinInfo(p) {
    const n=p.level;
    switch(p.type){
      case 'basic':return '적중 시 경험치 +1';
      case 'refresh':return '일반 핀 복구 · 발사당 1회';
      case 'crown':return '진화 +1단계 · 용사당 1회';
      case 'split':return '구슬 +'+n+'개 · 발사당 1회';
      case 'star':return '추가 경험치 +'+(5*n);
      default:return pins[p.type][2]+' +'+n;
    }
  }
  class Training{
    constructor(id,boosts) {
      this.id=id;
      this.boosts={...boosts};
      this.sword=this.fire=this.guard=this.xp=this.crowns=0;
      this.maxShots=this.remaining=3+this.boosts.charge;
      this.beginShot();
    }
    beginShot(){
      this.shotXP=0;
      this.mult=1;
      this.hits=0;
    }
    touch(peg){
      const {type,level}=peg;
      this.hits++;
      const gain=1+this.boosts.learn+(type==='star'?level*5:0);
      this.xp+=gain;
      this.shotXP+=gain;
      if(masteries.includes(type)) this[type]+=level;
      if(type==='crown') this.crowns++;
      return gain;
    }
    finishShot(){
      const bonus=this.shotXP*(this.mult-1);
      this.xp+=bonus;
      return bonus;
    }
    result(){
      const lv=1+Math.floor(this.xp/10);
      const {sword,fire,guard,boosts}=this;
      const lead=masteries.slice().sort((a,b)=>this[b]-this[a])[0];
      const tier=Math.min(3,[3,7,14].filter(n=>this[lead]>=n).length+this.crowns);
      const kind=tier===0?'rookie':sword>=3 && fire>=3 && lead!=='guard'?'arcane':lead;
      const bonus=1+tier*.09+boosts.forge*.18;
      const hp=Math.round((30+lv*7+guard*5)*bonus*(kind==='guard'?1.2:1));
      const atk=Math.round((3+lv*1.52+sword*.7+fire*1.1)*bonus*(kind==='fire'?1.22:1));
      return {lv,kind,tier,name:jobs[kind][tier],id:this.id,hp,maxHp:hp,atk,
        def:Math.floor(lv*.235+guard*.5+(kind==='guard'?tier+1:0)),
        speed:1.88+Math.min(.8,sword*.035)+(kind==='sword'?.26:0),
        crit:Math.min(.65,.05+fire*.022+(kind==='arcane'?.19:0))};
    }
  }
  const upgrades={
    learn:['star','별의 지혜','핀 적중 시 기본 경험치 +1',145,4],
    charge:['orb','추가 발사','용사 한 명당 발사 횟수 +1',240,2],
    twin:['split','쌍룡의 숨결','발사할 때마다 구슬 +1개. 가장 높은 배율을 적용해.',425,3],
    forge:['sword','용의 대장간','기본 공격력과 체력 +18%',135,6],
    income:['coin','황금 비늘','층 돌파 시 기본 골드 보상 +25%',95,3],
    life:['time','시간의 모래','이번 도전에서 용의 수명을 즉시 4년 늘려.',220,3],
  };
  const relics={
    lung:['fire','용의 폐','발사 전에 약하게, 보통, 강하게 중 하나로 힘을 조절해.',75,0],
    eye:['eye','용의 눈','예상 궤적이 핀에 두 번 더 튕길 때까지 보여.',105,0],
    wing:['wing','바람의 날개','발사 중 한 번, ← → 키를 눌러 구슬을 좌우로 밀어.',140,5],
    fang:['fang','쌍둥이 송곳니','마지막 발사의 구슬 수가 두 배로 늘어나.',250,10],
    gem:['gem','불멸의 보석','용사 한 명이 출격할 때마다 골드 50을 받아.',400,15],
    crown:['crown','용왕의 관','모든 용사가 한 단계 진화한 상태로 시작해.',650,20],
  };
  window.Training=Training;
  window.Rules={pins,pinInfo,upgrades,relics,masteries};
})();
