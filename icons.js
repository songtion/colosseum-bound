// Pixel sprites share a palette and a single-pixel ink outline.
(() => {
  const ink = {
    k: '#110e25', n: '#303057', b: '#57699a', s: '#97b7da', i: '#d0eeff', W: '#ffffff',
    T: '#53273a', t: '#953c21', o: '#db681d', g: '#ffa82e', y: '#ffdf46', Y: '#fff69d',
    D: '#721638', d: '#ba1a37', r: '#f83c37', R: '#ff7760', p: '#ffb8a4',
    B: '#1c3c8c', C: '#2466de', a: '#2fa8ff', c: '#46e6ff', I: '#aeffff',
    U: '#522796', u: '#883ae2', v: '#bc78ff', V: '#e2beff',
    L: '#075875', l: '#0aab89', m: '#3eea9a', M: '#a2ffcc'
  };
  const sprites = {
    sword: [
      '...........iWW',
      '..........iWWi',
      '.........iWWis',
      '........iWWisb',
      '.......iWWisb',
      '..Yy..iWWisb',
      '..yg.iWWisb',
      '...ogWWisb',
      '...YgyWib',
      '....gcyyo',
      '...snggyY',
      '.gWnb..og',
      'Yybb',
      'go'
    ],
    guard: [
      '......YY',
      '....YYygyg',
      '.YYyggaaCgggo',
      'YygccaIICaaogo',
      'YgcaacWWCaCCgo',
      'YgcaWWWWWWCCgo',
      'ygcaaaWWCCCCgo',
      'ygcaaaWWCCCBgo',
      '.ygacaIICCBgo',
      '.ygaCaIICBBgo',
      '..ygaCCBBBgo',
      '...ygBBBggo',
      '.....ygo',
      '......go'
    ],
    fire: [
      '......R',
      '......rR',
      '......rgR',
      '.....roggr',
      '..R..rgYgr',
      '..rRrgYYgor.R',
      '.roogyYYyorrR',
      '.rggyYygggoggr',
      'roggyyYgggggor',
      'rogyyYWYggygor',
      'rogYYWWWYYYyor',
      '.roYYWWWWWYyr',
      '..doyYYYYyyr',
      '....drrrod'
    ],
    star: [
      '......YY',
      '......Wy',
      '.....YWyg',
      '.....Yyyg',
      'YYYYYWyygyyyyy',
      'YWYYYYyyyggggo',
      '.gYYYyyyygggo',
      '..gYyyyygggo',
      '...gyyygggo',
      '..YYyygggggo',
      '..Yyyggogggt',
      '..yggo..ogot',
      '.Ygo......oot'
    ],
    split: [
      '.....VVVV',
      '....VWVvvv',
      '....VWvvuU',
      '....VvvuUU',
      '.....vuUU',
      '......ii',
      '...iWWWWWWi',
      '...V......V',
      '.VVVV....VVVV',
      'VWVvvv..VWVvvv',
      'VWvvuU..VWvvuU',
      'VvvuUU..VvvuUU',
      '.vuUU....vuUU'
    ],
    refresh: [
      '....MMMMMm...M',
      '..MMmmmmmmm.Mm',
      '.MMmlllllmmMmm',
      '.Mml.....Mmmml',
      'Mml.....Mmmmmm',
      'mml....Mllllll',
      'll..........LL',
      'LL..........Mm',
      'MMMMMMm....Mml',
      'Mmmmmm.....Mml',
      'Mmmml.....Mml',
      'MmMmmllllmmlL',
      'Mml.mmmmmmlL',
      'ml...llllL'
    ],
    crown: [
      '......WY',
      'YY....yg....YY',
      'yg...Yygg...yg',
      'Yyg..Yyyg..Yyg',
      'Ygygyyyyggyogo',
      '.ggyyorrygggo',
      '.YgyoRprrogyo',
      '.Ycyorrrroyco',
      '.gggyoddyggoo',
      '..otogyygoot',
      '.YWWYYYYyyygo',
      '.ggggggggoooo'
    ],
    heart: [
      '..RRR....RRR',
      '.RpRrr..RRrrr',
      'RpWWRrrRrrrrrd',
      'RWWRrrrrrrrrrd',
      'RpRrrrrrrrrrdd',
      'Rrrrrrrrrrrrdd',
      '.rrrrrrrrrrdd',
      '..drrrrrrrdd',
      '...drrrrrdd',
      '....drrrdd',
      '.....dddd',
      '......DD'
    ],
    coin: [
      '....YWWYyy',
      '..YYyyyyyygg',
      '.YWWoooooogyg',
      '.WYooggYggogo',
      'YyyogyWWyggogo',
      'YygogYWWyggogo',
      'YygoYWWYYygogo',
      'YygogYYYyogogo',
      'yygoggYYoggygo',
      '.yggggoogygyo',
      '.gyyyyyyyyygo',
      '..ogggggggot',
      '....oooooo'
    ],
    time: [
      'YWWYYYYyyygg',
      'gggggooooooo',
      '.WiRRRRRRis',
      '.iirrrrrdis',
      '..Wigrogib',
      '...siygib',
      '....sYgs',
      '....sygs',
      '...siyiib',
      '..Wisygisb',
      '.Wisygggisb',
      '.iiygogogsb',
      'YYWYYYYyyygg',
      'gggggooooooo'
    ],
    trophy: [
      '...YWYYYYyg',
      'YYWYyygggggyyy',
      'Yg.YWyyyogo.go',
      'Yg.YWyyyogo.go',
      '.gyYWyyggoggo',
      '..ggYyyggoog',
      '....gyyggo',
      '.....gggo',
      '......yg',
      '.....Yygo',
      '....yygggo',
      '...innnnnnb',
      '...sgYYYygb',
      '..bbnbbbnbnb'
    ],
    hammer: [
      '....iWW',
      '...iWiss',
      '..iWisBiW',
      '.iWissbBiW',
      'iWisssnBCiW',
      'WisbbbbnBCiWW',
      '.bbbnnygnBWiss',
      '...nYygonCissb',
      '....ygoo.bbbb',
      '...ygoo...bb',
      '..ygoo',
      '.ygoo',
      'igoo',
      'sb'
    ],
    shop: [
      '..YYyyyyyygg',
      '.YYyRRRrrrgyg',
      'YYorrrrdddgggo',
      'Ygotttttttoogo',
      'Yggggggggggggo',
      'kkkYWWYYyyokkk',
      'YYyyYgggggoyyo',
      'ygrrygkkgordgo',
      'ygrrygkkgodtgo',
      'ygrrrgoooottgo',
      'ggrrrddddtttgo',
      'yygggggggggggo',
      'goootttooootto'
    ],
    relic: [
      '......WW',
      '.....WVVv',
      '....WVVvvv',
      '...WVVvvuuv',
      '..WVVvvvuuuv',
      '..VYVVVvuuuU',
      '..VWvvvvuUuU',
      '..VvVVvuUUuU',
      '..VvVvvuuUuU',
      '..vvVvuuuuUU',
      '...vVvuUUUU',
      '....vvuuUU',
      '.....vuUU',
      '......uU'
    ],
    tower: [
      '.....y',
      '.....gRRrrrr',
      '.....grrrdd',
      '.....gddd',
      'iWi..iWi..iWi',
      'iss..iss..iss',
      'sisssisssissb',
      '.bbbbbbbbbbb',
      '..issskssbb',
      '..isskkksbb',
      '..isskkksbb',
      '..sbbbsbbbb',
      '.isississbbb',
      'sbbbbnnbbbnnb'
    ],
    target: [
      '....RRRrrr..Yy',
      '..RrriiiiiryYg',
      '.Rriiirrrrygo',
      '.Riiirriryoir',
      'RriirriiyoVird',
      'RiirrWiYgriiid',
      'RirrrWyrrrrsid',
      'RiirrWiWrrisrd',
      'Rriirriirrissd',
      '.riiiirrrissd',
      '.rriiisisssrd',
      '..drrrrrrrdd',
      '....dddddd'
    ],
    sound: [
      '......iW...i',
      '.....iWW....i',
      '....iWWW.i..ii',
      'WWWiWWWW..i..i',
      'iWWiWWWW..ii.i',
      'iWWiWWWi..ii.i',
      'iWWiWWWi..ii.i',
      'issiWWWi..i..s',
      '...siWWi.s..ss',
      '.....sWi....s',
      '......si...s'
    ],
    mute: [
      '.....iW',
      '....iWW',
      '...iWWW..R..R',
      'WWWiWWW.RRrrRR',
      'iWWiWWi..Rrrr',
      'iWWiWWi...rr',
      'iWWiWWi..Rrrr',
      'issiWWi.RRrrRR',
      '...siWi..r..r',
      '....sWi',
      '.....si'
    ],
    help: [
      '..gYYyYYyYYy',
      '.giWWWWWWWgo',
      'YYyyyyyyyyyg',
      'gybbbbbbbCgg',
      'gybaWWWWaaog',
      'gybWWccWWCog',
      'gybccciWWCog',
      'gybccWWCaCog',
      'gybaaWaCaCog',
      'gybaaaaCCCog',
      'gybaWWCCCBog',
      'gybCCCCBBBog',
      'ggyyyyyyyygg',
      '.oooooooooo'
    ],
    pause: [
      'WWWW...WWWW',
      'Wiii...Wiii',
      'Wiii...Wiii',
      'Wiii...Wiii',
      'Wiii...Wiii',
      'iiii...iiii',
      'iiii...iiii',
      'iiis...iiis',
      'iiis...iiis',
      'iiss...iiss',
      'ssss...ssss'
    ],
    play: [
      'WW',
      'WWi',
      'WWiii',
      'WWiiiii',
      'WWiiiiiii',
      'Wiiiiiiiiii',
      'Wiiiiiiiiis',
      'Wiiiiiiis',
      'Wiiiiis',
      'Wiiis',
      'iis',
      'ss'
    ],
    fast: [
      'Wi.....Wi',
      'WWi....WWi',
      'WWii...WWii',
      'WWiii..WWiii',
      'WWiiii.WWiiii',
      'Wiiiii.Wiiiii',
      'Wiiis..Wiiis',
      'Wiis...Wiis',
      'iis....iis',
      'ss.....ss'
    ],
    eye: [
      'R............R',
      '.RR........RR',
      '..rrRRRRRRrr',
      '.rdkggyyggkdr',
      'rdgYYykkYYyogd',
      'dyWWWykkYyyyyd',
      'dyyWYykkYygyyd',
      '.rogyykkgyogr',
      '..rogykkygor',
      '.ddroggggordd',
      'rr..ddrrdd..rr'
    ],
    wing: [
      '............WW',
      '..........WWii',
      '........WWWii',
      '.....Wiiiiii',
      '....iWissssWWW',
      '...iWiiiiiiii',
      '..iWiisssssW',
      '.iWiisWWWWW',
      '.iWiiissss',
      'iWiiisWWi',
      'iWiisss',
      'isiiis',
      's.ss'
    ],
    orb: [
      '....iWWIii',
      '..iWIciccais',
      '.iWcIccaaaacb',
      '.WiWWcaaaaCas',
      'iIWWIcaacaBCcb',
      'iIWIIcaacCCBCb',
      'icccaaacICCCCb',
      'iccaaacIcBCCCb',
      'iccaacICCCBBCs',
      'saaacICCCBBacs',
      '.icCIcCCBaaas',
      '.sICCBBaaaacb',
      '..scccccccsb',
      '....bbbbbb'
    ],
    fang: [
      '....gggggg',
      '...ogyygggo',
      '...gRRrrrrg',
      '...Yygggggg',
      '...WiWWiis',
      '...WWWWiis',
      '...iWWWisb',
      '....WWWisb',
      '....iWWis',
      '....iWWis',
      '...iWWis',
      '...iWis',
      '..iWis',
      '.iis'
    ],
    gem: [
      '....WWpppp',
      '..ppWWRRpppp',
      '.pWWRrrrRRppR',
      'pWpRRRrrrrRrRd',
      'pRrrrrrrrdddrd',
      '.prRrrRrdddrd',
      '..rRrrrrrdrd',
      '...rRrrrdrd',
      '....rRrddd',
      '.....rRdd',
      '......rd'
    ],
    crest: [
      '......YY',
      '......Wg........YY',
      '......YWg.......yg',
      '.......YYgy....ygo',
      '........Yyyg..ygoo',
      '.y.......ggyygggo',
      '.Yy....RRrooggggrRRR',
      '..yyg.RrrRRRooRRRrrrR',
      '...ggyyyyyrrrrrrRRRrrR',
      '....oyYYYYyygdrRRRRrrrR',
      '.RRRrroggggggordRRRRrrr',
      '..rrrRRRrrrrrdddRrrrrrrr',
      '...ddrrrrrrrrRrrdddrrdrr',
      '....rRRRrrrrrrRRRrdrdrrrrrrR',
      '..RRrrrRRrrrkkkRrrRRRRRRRRRrR',
      '.RrrrddrrrrrkyyYkkrRRRRRRkRrr',
      '.rdDddrrrrrdkogYykdrRprrrdrrr',
      '....drrRRrrrdkkkkkrRRrprrrrrr',
      '...drrrRrrrrrrddrrRRrrogggggo',
      '..drdrrrrrrdrrrdrrgoYYyWWygyy',
      '.dddrRrrrddddddggykWkkiWkkki',
      '.DdrRrrrddDddgYYgkkikkks',
      '..dRrrrdDddgYYgokkkdrrD',
      '..dRrrdDddgYyokkkdRRrrDd..i',
      '.drRrdDddgYgokkdRRrddddyYYy',
      '.drrdDddgYyokgrrRRRRrrryyyo',
      '.drdDddgYyooogygyyygggggtoo',
      '.ddD.ddgYgot..tttttttttt',
      '.dD..ddgyot',
      '.D....dgot'
    ]
  };

  const atlas = Object.create(null);
  function stamp(rows) {
    const width = Math.max(...rows.map(row => row.length));
    const canvas = document.createElement('canvas');
    canvas.width = width + 2;
    canvas.height = rows.length + 2;
    const g = canvas.getContext('2d');
    g.fillStyle = ink.k;
    for (let pass = 0; pass < 2; pass++) {
      rows.forEach((row, y) => {
        for (let x = 0; x < row.length; x++) {
          if (row[x] === '.') continue;
          if (pass === 0) {
            g.fillRect(x, y + 1, 3, 1);
            g.fillRect(x + 1, y, 1, 3);
          } else {
            g.fillStyle = ink[row[x]];
            g.fillRect(x + 1, y + 1, 1, 1);
          }
        }
      });
    }
    return canvas;
  }
  window.icon = (ctx, key, x, y, size = 24) => {
    if (!Object.hasOwn(sprites, key)) return;
    const src = atlas[key] ??= stamp(sprites[key]);
    const scale = size / Math.max(src.width, src.height);
    const w = Math.round(src.width * scale), h = Math.round(src.height * scale);
    const smooth = ctx.imageSmoothingEnabled;
    ctx.imageSmoothingEnabled = false;
    ctx.drawImage(src, Math.round(x - w / 2), Math.round(y - h / 2), w, h);
    ctx.imageSmoothingEnabled = smooth;
  };
})();
