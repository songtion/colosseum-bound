// The tower renders on a 712x98 pixel grid. Combat time and damage use no RNG
// from the pachinko board, so the same hero always gets the same run.
(() => {
  'use strict';
  const W = 712, H = 98, STEP = 102, GROUND = 81;
  const LEFT = 97, RIGHT = 255;
  const {floor, round, sin, cos, min, max, PI} = Math;
  const clamp = n => max(0, min(1, n));
  const lerp = (a,b,p) => a + (b-a)*p;
  const smooth = n => n*n*(3-2*n);
  const ink = '#0f0f22';
  const pixel = (c,x,y,w,h,color) => {
    c.fillStyle = color;
    c.fillRect(round(x),round(y),w,h);
  };
  const buffer = (w,h) => {
    const b = document.createElement('canvas');
    b.width=w;
    b.height=h;
    return b;
  };
  function glow(c,x,y,r,color) {
    const g = c.createRadialGradient(x,y,0,x,y,r);
    g.addColorStop(0,color);
    g.addColorStop(1,'#00000000');
    pixel(c,x-r,y-r,2*r,2*r,g);
  }

  // Paint each silhouette once. The sword, scarf, plume and wings animate separately.
  const atlas = new Map();
  function stamp(c,pattern,palette,x,y,s=1) {
    const key = pattern[0]+pattern.length+Object.values(palette).join('');
    if (!atlas.has(key)) {
      const sprite=buffer(max(...pattern.map(row=>row.length)), pattern.length);
      const context=sprite.getContext('2d');
      for (let j=0;j<pattern.length;j++) {
        for(let i=0;i<pattern[j].length;i++) {
          const color = palette[pattern[j][i]];
          if(color) pixel(context,i,j,1,1,color);
        }
      }
      atlas.set(key,sprite);
    }
    const sprite=atlas.get(key);
    c.drawImage(sprite,round(x),round(y),sprite.width*s,sprite.height*s);
  }
  const knight = [
    '      #######',
    '    ##WWWWWWW##',
    '   #WWWWWWHHHHH#',
    '  #WWWHHHHSSHHHH#',
    '  #WHHHHHHSSHHHH#',
    ' #HHHHHHHSSSSSSHH#',
    ' #SHHSSSSSSSWWWWWW#',
    ' #SSSSSHHWWWLLLLLL#',
    ' #LSSSHSL#########',
    ' #LSSSHL##CC###CC#',
    '  #LLSHL##WW###WW#',
    '   #LLHL#########',
    '    ##SLSSLLSLSS#',
    '    #AA##SL#S#L#',
    '   #BBAAC#######',
    '  ###WBBAAAAAB##',
    ' #WWHH#WBBBCC#SW#',
    '#HHSHHS#HHSSS#SH#',
    '#SLLLS#LHHSSS#SL#',
    ' #LLL#LSSSSSS#LL#',
    '  #S#LTTTTGYTT##',
    '  #LL#LLLLYTLL#',
    '   ##SHHSS#SSH#',
    '   #LSSSL#LSSL#',
    '   #LLLL# #LLL#',
    '  #SSSSS# #SSSS#',
    '  ####### ######'
  ];
  const colors = {
    rookie:['#165584','#16b1c7','#89fbfc'],
    sword:['#982240','#eb3741','#ffac4b'],
    fire:['#b6351c','#ff7912','#fff479'],
    guard:['#127774','#36d397','#c6ffbb'],
    arcane:['#5c1b98','#c154f8','#ffa7fe']
  };
  function adventurer(c,x,y,h,time,attack=0,run=0) {
    const [A,B,C]=colors[h?.kind] || colors.rookie;
    const tier=h?.tier||0;
    const bob = run ? round(1.25*sin(time*29)) : Number(sin(time*4)>0);
    const gold = tier>1 ? '#ffca50' : '#7588a7';
    x=round(x); y=round(y);
    const wave = round(sin(time*6)*1.6);
    for(let i=0;i<16;i++) {
      const u=x-4-i, v=y-13+bob+sin(i*.41+time*6)*1.5+i*(run ? .06 : .31);
      pixel(c,u,v,1,6,ink);
      pixel(c,u,v+1,1,3,B);
      pixel(c,u,v+3,1,2,A);
      if(i<12) pixel(c,u,v+1,1,1,C);
    }
    // plume
    pixel(c,x-5,y-30+bob,8,3,ink);
    pixel(c,x-7,y-29+bob,7,3,A);
    pixel(c,x-5,y-29+bob,7,2,B);
    pixel(c,x-5,y-29+bob,5,1,C);
    pixel(c,x-9,y-28+bob+wave/2,5,2,B);
    pixel(c,x-10,y-27+bob+wave/2,4,1,A);
    if(tier===3) {
      for(let i=0;i<5;i++) {
        pixel(c,x-5+i*2,y-31+bob,2,1,'#fff899');
        if(!(i%2)) pixel(c,x-5+i*2,y-33+bob,2,2,'#ffba35');
      }
    }
    const wizard=h?.kind==='fire', arcane=h?.kind==='arcane';
    stamp(c,knight,{
      '#':ink,W:'#fffffc',H:arcane?'#e3caff':'#c6d9f3',S:gold,L:'#374664',
      G:'#ffd981',Y:'#d99332',T:'#87462e',A,B,C
    },x-10,y-27+bob);
    if(run) {
      const dx=round(sin(time*31)*3);
      pixel(c,x-7-dx,y-2,7,3,ink);
      pixel(c,x-6-dx,y-2,6,2,gold);
    }
    if(wizard) {
      // Bent wizard's cap.
      for(let i=0;i<=10;i++) {
        const w=round(10-i*.85), sy=y-22-i+bob, cx=x-round(i*i*.08);
        pixel(c,cx-w-1,sy,2*w+2,1,ink);
        pixel(c,cx-w,sy,2*w,1,i<3?B:'#a73939');
        pixel(c,cx+w-2,sy,2,1,i<3?C:'#ef7041');
      }
      pixel(c,x-12,y-22+bob,24,2,'#65213a');
      pixel(c,x-11,y-22+bob,22,1,'#ff9847');
    } else if(arcane) {
      for(let i=0;i<8;i++) {
        pixel(c,x-8-i,y-22-round(i*1.2)+bob,2,8-i,i<6?B:C);
        pixel(c,x-8-i,y-22-round(i*1.2)+bob,1,2,'#ffdfff');
      }
    }
    // Angled broadsword. Drawn in pixel cross-sections to keep crisp edges.
    const tilt=(wizard ? .2 : .4)+attack*1.1+sin(time*3)*.035;
    const sx=x+8+attack*2, sy=y-9-attack*2+bob;
    function band(length,start,rad,color) {
      for(let i=start;i<length;i++) {
        for(let j=-rad;j<=rad;j++) {
          pixel(c,sx+i*sin(tilt)+j*cos(tilt),sy-i*cos(tilt)+j*sin(tilt),2,2,color);
        }
      }
    }
    if(wizard) {
      band(16,-8,1,ink); band(16,-7,0,'#d08738');
      const ax=sx+16*sin(tilt), ay=sy-16*cos(tilt);
      for(let i=-4;i<=4;i++) {
        const w=5-Math.abs(i);
        pixel(c,ax-w,ay+i,2*w,1,B);
        if(w>1) pixel(c,ax-w+1,ay+i,2*w-2,1,C);
      }
      glow(c,ax,ay,8,'#ffe92767');
    } else {
      const len=tier>=2?19:17;
      band(len,-3,2,ink); band(len-1,3,1,tier ? B : '#8caee4');
      band(len,3,0,tier ? C : '#ffffff');
      band(4,1,4,ink);
    }
    band(3,2,3,'#ffd068'); band(2,-2,1,'#8191ad');
    if(h?.kind==='guard') {
      for(let i=0;i<10;i++) {
        const w=i<6?5:10-i;
        pixel(c,x-7-w,y-13+i,w*2,1,ink);
        pixel(c,x-6-w,y-13+i,w*2-2,1,i===0?'#ffe77b':A);
      }
      pixel(c,x-8,y-12,2,7,C);
      pixel(c,x-10,y-10,6,2,C);
    }
  }
  window.drawKnight = (ctx,x,y,scale=1,hero=null,time=0) => {
    ctx.save();
    ctx.imageSmoothingEnabled=false;
    ctx.translate(round(x),round(y));
    ctx.scale(scale*2,scale*2);
    adventurer(ctx,0,0,hero,time);
    ctx.restore();
  };
  const slime = [
    '       ########',
    '     ##BGWWWGGG##',
    '    #BGWWGGGGGGGG#',
    '   #BGWGGGGGGGGGGG#',
    '   #BGGGGGGGGGGGGG#',
    '  #BGGGGGGGGGGGGGGG#',
    '  #GGGGGGGGGGGGGGGG#',
    ' #GGG##GGGGGG##GGGGG#',
    ' #GGG##GGGGGG##GGGGB#',
    '#GGGG##GGGGGG##GGGGBB#',
    '#BGGG##GGGGGG##GGGBBB#',
    '#BBGGGGGGGGGGGGGBBBBB#',
    '#BBBBGGGGGGGGGBBBBBBA#',
    ' #ABBBBBBBBBBBBBBAAA#',
    '  ##AAAAAAAAAAAAAA##',
    '    ##############'
  ];
  const bat = [
    '   ##        ##',
    '   #M#      #M#',
    '   #MM######MM#',
    '  #MBPPPPPPPPBM#',
    ' #MBBBWWPPPPBBBM#',
    ' #MBBBBBBBBBBBBM#',
    '#MBB##########BBM#',
    '#MB#WWWRRRRWWW#BM#',
    '#MB#WWRR##RRWW#BM#',
    '#MB#WWRR##RRWW#BM#',
    '#MMB#WRR##RRW#BMM#',
    ' #MMB#WRRRRW#BMM#',
    ' #MMMB######BMMM#',
    '  #MMMMMMMMMMMM#',
    '   ##MMMMMMMM##',
    '     ########'
  ];
  const goblin = [
    '            ##',
    '        ####RR#',
    '      ##ORRRO#',
    '     #YOOROOO#',
    '    #YGOOORRRR#',
    '   #GGGGGGGGGGG#',
    '  #BGGGGGGGGGGGB#   ##',
    '  #BGGGGGGGGGGGB####G#',
    '  ##GGGGGGG##GGGGGGGG#',
    '  #Y##GGG##YYGGGGGGB#',
    ' ##Y#Y#G#Y#YYGBGGBB#',
    '#BGBBYGBGYYBBGBBBB#',
    ' #BBBGGBBGGGBB###',
    '   #B#########',
    '   #BW####W#B#',
    '    #BGGGBBB##',
    '   #R#######R#',
    '  #BORROORRROG#',
    '  #BBBOOOOOBBGG#',
    '   ##BBBBBB#BBB#',
    '    #RRYYRR####',
    '    #######BB#',
    '    #BGGB#GGB#',
    '   #BBBB#BBBBB#',
    '   ##### #####'
  ];
  const skeleton = [
    '     ########',
    '   ##WWWWWWWW##',
    '  #WWWWWGGWWWWW#',
    '  #WWWGGGWWWWWW#',
    ' #WWWWWWWWWWGWWW#',
    ' #WWWWWWWWWWWWGG#',
    ' #GWWWGGWWWWWGGG#',
    ' #W###GG####WGGG#',
    ' #W#R#WG#RR#WGGG#',
    ' #W###WW####WGG#',
    '  #WWW##WWWWW##',
    '   #GWGGGWGGG#',
    '   #GW#W#W#G#',
    '    #G#G#GG#',
    '  #######GG####',
    ' #WG#GGGGGG#WWG#',
    ' #GG#RG##G##GGG#',
    '  ##RGGGGGG####',
    ' #W##RG##G##G#',
    ' ##RRGGGGGG#G#',
    '   ##RRRRRR###',
    '    #GRR#GG#',
    '   #WG## #GG#',
    '   #GG#  #WG#',
    '   #GG#  #GG#',
    '  #WWG# #WWG#',
    '  ##### #####'
  ];
  const demon = [
    ' #                  #',
    '#W#                #W#',
    '#G#                #G#',
    '#G#      ##        #G#',
    '#WG#  ###RR###    #GW#',
    '#GW###RROORRRR####GWG#',
    ' #GG#RROORRRRRRR#GGG#',
    '  ##ROORRRRRRRRRRR##',
    '  #RROORRRRRRRRRRRR#',
    '  #MRRMMRRRRRMMRRRM#',
    '  #MRR##MMRMM##RRRM#',
    '  #MM#YY##M##YY#RRM#',
    '  #MM#YYYYMYYYY#RMM#',
    '   #MM###MMM###RMM#',
    '   #MMMRRMMMRRRMMM#',
    '   #MW#########WMM#',
    '   #MMW#W#W#W#WMM#',
    '  #RRMMMMMMMMMMMMR#',
    ' #RORR##MMMMM##RRO#',
    ' #RRRR##G###G##RRR#',
    ' #MRYR##GGYGG##RYRM#',
    ' #MMR#M#GGGGG#M#RMM#',
    '  ###MMMRRRRRMMM###',
    '    #RRR#   #RRR#',
    '   #MMMR#   #MMMR#',
    '   ######   ######'
  ];
  const monsters=[
    [slime,'이끼 슬라임'], [bat,'외눈박쥐'], [goblin,'불꽃 고블린'],
    [skeleton,'해골 병사'], [demon,'심연의 수문장']
  ];
  const bosses=[
    ['심연의 수문장','#dd383c','#77233e','#ff9226','#f4ac43'],
    ['서리 군주','#538deb','#352566','#86f6ff','#cdfcff'],
    ['역병 군주','#50ba70','#1e4a58','#9eec45','#f2fc89'],
    ['악몽의 군주','#a050df','#542262','#fc85f5','#f3ccfb'],
    ['황금 군주','#f88a2c','#81234c','#ffdf70','#fffdc8']
  ];
  const bossAt=f=>bosses[(f/5-1)%bosses.length];
  function creature(c,x,y,e,time,attack) {
    const id=e.type;
    const s=id===4 ? 2:1;
    const bob=round(sin(time*4+e.floor));
    const palette={
      '#':ink,W:'#fff9df',Y:'#fff474',O:'#ff9226',R:'#dd383c',G:'#98ea48',
      B:'#408a3c',M:'#77233e'
    };
    const pattern=monsters[id][0],sw=max(...pattern.map(row=>row.length));
    let top=y-pattern.length*s;
    switch(id) {
      case 0:
        palette.G='#9bee42'; palette.A='#1c744e'; palette.B='#57bf35';
        top+=bob; break;
      case 1: {
        top-=6+round(sin(time*4)*2);
        palette.M='#54287d'; palette.B='#a75dec'; palette.P='#f4afff'; palette.R='#f92b60';
        for(const sign of [-1,1]) {
          for(let i=0;i<14;i++) {
            const h=round(top+3-i*.6+sin(time*12)*i*.55);
            const u=x+(7+i)*sign, wing=round(14-i*.7+sin(i*1.3)*2);
            pixel(c,u,h,1,wing+2,ink); pixel(c,u,h+1,1,wing,palette.M);
            pixel(c,u,h+1,1,2,palette.B);
          }
        }
        break;
      }
      case 2: case 3: {
        if(id===3) palette.G='#b0a8ae';
        top+=bob;
        const wx=round(x-12-6*attack), wy=y-6;
        for(let pass=0;pass<2;pass++) for(let i=0;i<14;i++){
          const u=wx-round(i*(.29+attack)), v=round(wy-i+attack*i);
          if(!pass) pixel(c,u-1,v-1,4,3,ink);
          else pixel(c,u,v,2,1,i<4?'#b6612d':'#deebff');
        }
        pixel(c,wx-4,wy-4,7,2,'#e88531');
        break;
      }
      case 4:
        [,palette.R,palette.M,palette.O,palette.G]=bossAt(e.floor);
        glow(c,x,y-12,42,palette.R+'60');
        top+=bob;
    }
    stamp(c,pattern,palette,x-sw*s/2,top,s);
  }

  const digits = {
    '0':'01110100011001110101110011000101110', '1':'00100011000010000100001000010001110',
    '2':'01110100010000100110010001000011111', '3':'11110000010000101110000010000111110',
    '4':'00010001100101010010111110001000010', '5':'11111100001111000001000011000101110',
    '6':'00110010001000011110100011000101110', '7':'11111000010001000100010000100001000',
    '8':'01110100011000101110100011000101110', '9':'01110100011000101111000010001001100',
    'F':'11111100001000011110100001000010000', '+':'00000001000010011111001000010000000'
  };
  function number(c,text,x,y,color) {
    text=String(text);
    x=round(x-3*text.length);
    for(const ch of text) {
      const glyph=digits[ch];
      if(glyph) for(let i=0; i<35; i++) if(glyph[i]==='1') pixel(c,x+i%5,y+floor(i/5),1,1,color);
      x+=6;
    }
  }
  function stone(c,x,y,w,h,base,light,shadow) {
    pixel(c,x,y,w,h,base);
    pixel(c,x,y,w,1,light);
    pixel(c,x,y+1,1,h-2,light);
    pixel(c,x+w-1,y+1,1,h-1,shadow);
    pixel(c,x,y+h-1,w,1,shadow);
  }
  // Repeating panorama layers use independent travel distances. Only the
  // torches, sprites and transient effects are repainted each frame.
  const PERIOD=STEP*8;
  function panorama() {
    let seed=1527;
    const random=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
    const layer=()=>buffer(PERIOD,H);
    const sky=layer(), hills=layer(), ruins=layer(), bridge=layer();
    let c=sky.getContext('2d');
    const grad=c.createLinearGradient(0,0,0,81);
    grad.addColorStop(0,'#141331');
    grad.addColorStop(.39,'#44397e');
    grad.addColorStop(.74,'#9565ad');
    grad.addColorStop(1,'#e79b9c');
    pixel(c,0,0,PERIOD,H,grad);
    for(let i=0;i<245;i++) {
      const x=random()*PERIOD,y=random()*61;
      if(i%18===0) {
        pixel(c,x-1,y,3,1,'#ffdcfc90');
        pixel(c,x,y-2,1,5,'#e6e1ff77');
      }
      pixel(c,x,y,1,1,i%3?'#e6d6ff8a':'#e8e7ff');
    }
    // A bright moon partly veiled by ribbons of mist.
    const mx=155,my=25;
    glow(c,mx,my,48,'#b2d1ff8c');
    glow(c,mx,my,25,'#d2f9ffaa');
    for(let j=-14;j<=14;j++) {
      const w=round(Math.sqrt(206-j*j));
      pixel(c,mx-w,my+j,w*2,1,j<7?'#fff4d7':'#ffdbb4');
      if(j>-9&&j<2) pixel(c,mx+w-3,my+j,2,1,'#ffe9c7');
    }
    for(let i=0;i<62;i++) {
      const x=random()*PERIOD,y=18+random()*36;
      const w=12+floor(random()*56);
      for(let j=0;j<4;j++) {
        pixel(c,x+j*w*.1,y-j,round(w*(1-j*.24)),1,j?'#dac4ff14':'#f6d5ff35');
      }
    }
    c=hills.getContext('2d');
    for(let depth=0;depth<2;depth++) {
      for(let x=0;x<PERIOD;x++) {
        const a=x*2*PI/PERIOD;
        const y=round(51+depth*13+6*sin(a*5+depth)+5*cos(a*9)+4*sin(a*16+depth)+3*cos(a*33)+random()*2);
        pixel(c,x,y,1,H-y,depth?'#433d76':'#584a8a');
        pixel(c,x,y,1,2,depth?'#4e4886':'#69589c');
      }
    }
    // The roofs have steep stepped gables, tiny lancet windows and pennants.
    function spire(x,y,r,high,body,west,roof,light) {
      pixel(c,x-r,y,r*2,82-y,body);
      pixel(c,x-r,y,r,82-y,west);
      for(let i=0;i<high;i++) {
        const w=max(1,round((r+2)*(1-i/high)));
        pixel(c,x-w,y-i,w*2,1,roof);
        pixel(c,x-w,y-i,1,1,west);
      }
      pixel(c,x,y-high-4,1,6,roof);
      if(r>=6) {
        pixel(c,x+1,y-high-3,6,2,'#a84375');
        pixel(c,x+4,y-high-2,5,1,'#a84375');
        pixel(c,x-r-1,y+1,r*2+2,2,roof);
      }
      for(let i=y+5;i<75;i+=8) {
        for(let j=-r+2;j<r;j+=4) {
          if(random()<.24)continue;
          pixel(c,x+j,i,1,3,random()<.47?light:roof);
        }
        pixel(c,x-r,i+5,r*2,1,roof);
      }
    }
    for(let i=0;i<38;i++) {
      const x=8+floor(random()*(PERIOD-16));
      spire(x,49+floor(19*random()),3+floor(random()*2),9,'#3e3368','#4c3f7b','#342f61','#f59e82');
    }
    c=ruins.getContext('2d');
    for(const x of [37,330,587,745]) {
      const top=30+floor(random()*12);
      const turrets=[[0,top,8,21],[13,top+14,5,13],[-13,top+10,5,15],[-24,top+21,4,11],[24,top+25,4,12]];
      for(const [dx,y,r,h] of turrets) {
        spire(x+dx,y,r,h,'#211e45','#2d2957','#171937','#e5a570');
      }
      pixel(c,x-21,top+27,42,26,'#211e45');
      for(let i=-18;i<=18;i+=6) pixel(c,x+i,top+30,2,5,'#e9977055');
    }
    for(let i=0;i<PERIOD;i+=2) {
      const y=71+round(4*sin(8*PI*i/PERIOD)+random()*5);
      pixel(c,i,y,2,84-y,'#1b193c');
      if(random()<.46) {
        const h=floor(random()*16);
        for(let j=0;j<h;j+=2){
          const r=round(j*.21);
          pixel(c,i-r,y-h+j,1+r*2,2,'#1b193c');
        }
      }
    }
    c=bridge.getContext('2d');
    for(let x=0;x<PERIOD;x+=17) {
      stone(c,x,70,17,6,'#282743','#49466b','#15142d');
      stone(c,x,65,9,6,'#24233d','#514f6e','#171630');
      if(random()<.35) pixel(c,x+1,64,4,2,'#35304e');
    }
    for(let i=0;i<PERIOD;i+=STEP*2) {
      const x=i+TORCH;
      for(let j=0;j<3;j++) stone(c,x-5,55+j*7,10,7,'#38304c','#604763','#16152c');
      stone(c,x-7,53,14,4,'#684653','#b8715b','#17142a');
      stone(c,x-9,51,18,3,'#5f3749','#d48043','#1b1731');
      for(let z=-1;z<=1;z+=2) {
        pixel(c,x+8*z,46,2,6,'#291729');
        pixel(c,x+7*z,48,1,4,'#b55435');
      }
    }
    pixel(c,0,76,PERIOD,22,'#141328');
    for(let x=0;x<PERIOD;x+=17){
      stone(c,x,76,17,5,'#403c5e','#6f6481','#282944');
      stone(c,x,81,17,4,'#555072','#938ca0','#2b2948');
      stone(c,x,86,17,9,'#302b48','#494363','#1b1b34');
      pixel(c,x+3,78,floor(12*random()),1,'#6a6180');
      if(random()<.3) pixel(c,x+8,87,4,1,'#574c6e');
      if(x%STEP===0) stone(c,x+6,86,5,8,'#514666','#887a87','#13132c');
    }
    return {sky,hills,ruins,bridge};
  }
  const TORCH=16;
  let layers;
  function landscape(c,travel,t) {
    if(!layers) layers=panorama();
    const scroll=(image,speed)=>{
      const dx=round(travel*speed)%PERIOD;
      c.drawImage(image,-dx,0);
      if(PERIOD-dx<W)c.drawImage(image,PERIOD-dx,0);
    };
    c.drawImage(layers.sky,0,0);
    scroll(layers.hills,.14);
    scroll(layers.ruins,.36);
    scroll(layers.bridge,1);
    for(let x=TORCH-round(travel)%(2*STEP);x<W+24;x+=2*STEP) {
      if(x< -24)continue;
      const k=t+x*.015;
      glow(c,x,48,31+round(2*sin(k*8)),'#ff732c98');
      glow(c,x,48,13,'#ffa82fba');
      for(let i=0;i<15;i++) {
        const w=max(0,round((14-i)*.38+sin(k*10+i*.7)));
        const u=round(x+sin(k*7+i*.43)*i*.18);
        pixel(c,u-w-1,50-i,2*w+2,1,'#e84c17');
        pixel(c,u-w,50-i,2*w,1,'#ff9e23');
        if(w>1)pixel(c,u-w+1,50-i,2*w-2,1,'#fff18c');
      }
      for(let i=0;i<5;i++) {
        const p=(k+i/5+1)%1;
        pixel(c,x+sin(k*4+i*3)*6,41-15*p,1,1,p<.5?'#ffda69':'#f87835');
      }
    }
  }
  function marker(c,x,f,current) {
    const boss=f%5===0;
    const fg=boss?'#ffd987':current?'#fff3ca':'#d9e1ff';
    const trim=boss?'#d38e43':current?'#b09770':'#636086';
    const w=10+String(f).length*3;
    pixel(c,x-w+2,5,w*2-4,15,ink);
    pixel(c,x-w,7,w*2,11,ink);
    pixel(c,x-w+1,7,w*2-2,11,trim);
    pixel(c,x-w+2,6,w*2-4,13,trim);
    pixel(c,x-w+2,8,w*2-4,9,'#14132a');
    pixel(c,x-w+3,7,w*2-6,11,'#14132a');
    number(c,f+'F',x,9,fg);
    pixel(c,x-2,19,4,1,trim);
    pixel(c,x-1,20,2,1,trim);
  }

  function enemyAt(f) {
    const type=(f-1)%5, boss=type===4;
    const growth=f<=100?1:1+(f-100)*.02;
    const hp=round((8+f*10)*growth*(boss?1.8:1));
    return { type, boss, hp, maxHp:hp, floor:f, name:boss?bossAt(f)[0]:monsters[type][1],
      atk:round((4+3*f)*growth*(boss?1.38:1)) };
  }
  function meter(c,x,y,w,value,color) {
    pixel(c,x-w/2-1,y-1,w+2,5,ink);
    pixel(c,x-w/2,y,w,3,'#3e243c');
    const amount=round(clamp(value)*w);
    pixel(c,x-w/2,y,amount,3,color);
    pixel(c,x-w/2,y,amount,1,'#ffffff70');
  }
  function impact(c,x,y,age,amount,cr,hero,kind) {
    if(age>.45||!amount) return;
    const color=hero?'#ff775e':cr?'#ffce43':'#fff3ca';
    if(age<.16) {
      const t=age/.16;
      const [dark,mid,light]=colors[kind] || ['#ef5435','#ff9548','#fff7c2'];
      glow(c,x,y,round(26-t*16),mid+'a1');
      if(kind==='fire'||kind==='arcane') {
        for(let k=-3;k<=3;k++) {
          const rise=round(9+7*cos(k*1.8)+t*14), u=x+k*3;
          pixel(c,u,y-rise,3,rise,dark);
          pixel(c,u,y-rise+2,2,rise-2,mid);
          pixel(c,u,y-rise+2,1,2,light);
        }
      }
      for(let k=0;k<9;k++) {
        const a=k*PI*2/9, r=(12+t*16)*(k%2 ? .6 : 1);
        pixel(c,x+r*cos(a),y+r*sin(a),2,2,k%2?light:mid);
      }
      for(let j=-12;j<13;j++) {
        pixel(c,x+j,y-j*(hero?-1:1),2,2,color);
      }
    }
    y=round(y-17-17*Math.sqrt(age/.45));
    c.save();
    c.globalAlpha=clamp((.45-age)*10);
    if(cr) {
      c.translate(round(x),y);
      c.scale(2,2); x=0; y=0;
    }
    for(let i=-1;i<=1;i++) for(let j=-1;j<=1;j++) number(c,amount,x+i,y+j,ink);
    number(c,amount,x,y,color);
    c.restore();
  }

  class Tower {
    constructor() {
      this.onEvent=()=>{};
      this.time=0;
      this.endless=false;
      this.preview=null;
      this.reset();
    }
    reset() {
      this._carry=0;
      this.hero=null;
      this.active=false;
      this.floor=1;
      this.enemy=enemyAt(1);
      this.phase='idle';
      this.elapsed=0;
      this.heroHit=this.enemyHit=10;
    }
    start(hero) {
      this.reset();
      this.hero={...hero};
      this._speed=1+.68*clamp((hero.atk-160)/600);
      this.active=true;
      this._enter();
    }
    resume() {
      if(this.phase==='win' && this.endless) {
        this.active=true;
        this.elapsed=0;
        this.phase='climb';
      }
    }
    _enter() {
      this.enemy=enemyAt(this.floor);
      this.phase='approach';
      this.elapsed=0;
      this.heroHit=this.enemyHit=10;
      // Only shorten trivial encounters. Fighting time is never changed.
      const ratio=this.hero.atk/this.enemy.hp;
      this.fast=ratio>=1?min(4,1+ratio*.68):this.hero.lv>=80?1.35:1;
      this.approach=.22/this.fast;
      this.climb=.34/this.fast;
      this.finish=.20/this.fast;
      this.cooldown=0;
      this.enemyCooldown=.23;
      this.strikes=0;
      this.onEvent('climb',{floor:this.floor});
    }
    _tick(dt) {
      this.elapsed+=dt;
      this.heroHit+=dt;
      this.enemyHit+=dt;
      const e=this.enemy, h=this.hero, f=this.floor;
      if(this.phase==='approach' && this.elapsed>=this.approach) {
        this.phase='fight';
        this.elapsed=0;
      }
      if(this.phase==='fight') {
        this.cooldown-=dt;
        this.enemyCooldown-=dt;
        if(this.cooldown<=0) {
          this.critical=((f*37+(this.strikes++)*67)%100)<100*h.crit;
          this.damage=max(1,round(h.atk*(this.critical?2:1)));
          this.enemyHit=0;
          this.cooldown+=1/max(1,h.speed);
          e.hp=max(0,e.hp-this.damage);
          this.onEvent('hit',{hero:false});
          if(!e.hp) {
            this.phase='loot';
            this.elapsed=0;
            this.onEvent('kill',{floor:f,boss:e.boss});
            return;
          }
        }
        if(this.enemyCooldown<=0) {
          this.received=max(1,round(e.atk-h.def));
          this.heroHit=0;
          this.enemyCooldown+=.72;
          h.hp=max(0,h.hp-this.received);
          this.onEvent('hit',{hero:true});
          if(!h.hp) {
            this.phase='dead';
            this.elapsed=0;
            this.active=false;
            this.onEvent('death',{floor:f});
          }
        }
      } else if(this.phase==='loot' && this.elapsed>=this.finish) {
        this.elapsed=0;
        if(f===100&&!this.endless) {
          this.phase='win';
          this.active=false;
          this.onEvent('win',{floor:f});
        } else this.phase='climb';
      } else if(this.phase==='climb' && this.elapsed>=this.climb) {
        this.floor++;
        this._enter();
      }
    }
    update(dt) {
      if(!Number.isFinite(dt)||dt<=0) return;
      this.time+=dt;
      if(!this.active) {
        this.elapsed+=dt;
        this.heroHit+=dt;
        this.enemyHit+=dt;
        return;
      }
      // Fixed-step strikes keep the result identical on 1x, 2x and 4x.
      this._carry+=dt*this._speed;
      while(this._carry>=1/120 && this.active) {
        this._carry-=1/120;
        this._tick(1/120);
      }
      if(!this.active) this._carry=0;
    }
    draw(ctx) {
      if(!this.scene) this.scene=buffer(W,H);
      const c=this.scene.getContext('2d');
      c.imageSmoothingEnabled=false;
      const t=this.time, h=this.hero||this.preview;
      const climb=this.phase==='climb'?clamp(this.elapsed/this.climb):0;
      const progress=smooth(climb);
      const scroll=round(STEP*progress);
      const run=this.phase==='approach'?smooth(clamp(this.elapsed/this.approach)):this.phase==='idle'?0:1;
      const swing=clamp(1-this.enemyHit/.17), strike=clamp(1-this.heroHit/.18);
      const approach=this.enemy.boss?136:143;
      const target=round(lerp(RIGHT,188,run)-6*strike+6*swing);
      const heroX=round(lerp(LEFT,approach,run)+8*swing-4*strike);
      const x=round(lerp(heroX,LEFT,progress));
      const y=GROUND-round(4*sin(PI*climb));
      landscape(c,(this.floor-1)*STEP+scroll,t);
      for(let i=0;i<6;i++) {
        const f=this.floor+i;
        const e=i===0?this.enemy:enemyAt(f);
        const u=(i?RIGHT+i*STEP:target)-scroll;
        if(u>W+46)break;
        if(e.hp>0) {
          const w=e.boss?47:34;
          pixel(c,u-w/2,GROUND-1,w,2,'#0b0d20c0');
          c.save();
          c.translate(u,GROUND);
          const zoom=e.boss?1:e.type===0?1.65:1.4;
          c.scale(zoom,zoom);
          creature(c,0,0,e,t+f,i?0:strike);
          c.restore();
          marker(c,u,f,i===0);
          if(!i) meter(c,u,GROUND+5,w,e.hp/e.maxHp,'#fc5d69');
        }
        if(i===0&&this.hero) {
          impact(c,u+15,GROUND-(e.boss?24:19),this.enemyHit,this.damage,this.critical,false,h.kind);
          if(e.hp===0 && this.enemyHit<.6) {
            const p=clamp(this.enemyHit*2.5);
            for(let k=0;k<5;k++) {
              const cy=GROUND-10-20*p-(k%2)*6;
              pixel(c,u+(k-2)*p*13,cy,3,4,'#ffac1f');
              pixel(c,u+(k-2)*p*13,cy,2,2,'#fff492');
            }
          }
        }
      }
      if(!climb) pixel(c,x-20,y-1,40,2,'#0b0d20b0');
      c.save();
      c.translate(x,y);
      c.scale(1.5,1.5);
      if(this.phase==='dead') {
        c.rotate(-PI/2*clamp(this.elapsed*5));
        c.globalAlpha=1-clamp(this.elapsed*.9);
      }
      adventurer(c,0,0,h,t,swing,this.phase==='approach'||!!climb);
      c.restore();
      meter(c,x,GROUND+5,42,this.hero?h.hp/h.maxHp:1,'#39eeb4');
      if(this.hero&&!climb) impact(c,x-4,y-25,this.heroHit,this.received,false,true);
      ctx.save();
      ctx.imageSmoothingEnabled=false;
      ctx.drawImage(this.scene,0,0,W*2,H*2);
      ctx.restore();
    }
  }
  window.Tower=Tower;
})();
