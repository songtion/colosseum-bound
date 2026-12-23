shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;

// Hand-painted finish for code-sculpted fighters, without any texture files.
// COLOR rgb paint, a occlusion. UV metal, gloss. UV2 glow, wear + 2*grain.
uniform vec3 reaction;
// Shared bodies: skin (slot 1) and cloth (slot 2) are painted round mid grey and tinted here.
uniform vec3 tone_skin=vec3(.72,.5,.38);
uniform vec3 tone_cloth=vec3(.5,.2,.18);
// Heads put together from parts (HeroMix.cs): hair (slot 3), iris (slot 4), skull and forehead width.
uniform vec3 tone_hair=vec3(.3,.2,.14);
uniform vec3 tone_eye=vec3(.48,.29,.15);
uniform float eye_glow=0.;
uniform vec2 skull=vec2(1.);
// Skin surface: 0 flesh, 1 fur, 2 scales, 3 bone.
uniform float hide=0.;
// 1 in the debt cellar: candlelight from both sides, red glow behind, slow breathing.
uniform float cellar=0.;
// 1 turns any sculpt into weathered statuary.
uniform float stone=0.;
// The game's finish: broad even colour, crisp painted edges, neutral daylight. --old-look turns it off.
uniform float clean=1.;
// 1 for coins and goods shown on their own: true gold, no darkening towards the ground.
uniform float gilt=0.;
// Fighters and animals carry their light with them, brushed on from above as in World of Warcraft:
// this much of the light belongs to the piece itself, the rest to the arena. 0 for weapons and goods.
uniform float drawn=0.;
// Whose crest the cape carries: the class, 0 to 7.
uniform int crest=0;
// Joints inside one piece (BeastMoves.cs): beyond fold_at along fold_dir.xyz the piece turns by
// fold_turn (pitch, yaw), eased in over fold_dir.w metres. Zero width: no joint.
uniform vec4 fold_dir0=vec4(0.); uniform vec3 fold_at0=vec3(0.); uniform vec2 fold_turn0=vec2(0.);
uniform vec4 fold_dir1=vec4(0.); uniform vec3 fold_at1=vec3(0.); uniform vec2 fold_turn1=vec2(0.);
varying vec3 world;
varying vec3 spot;
varying vec3 facing_out;
varying flat float grain;
varying flat float slot;
varying float wear;

vec3 swing(vec3 q,vec2 a) {
    float c=cos(a.x),s=sin(a.x); q=vec3(q.x,c*q.y-s*q.z,s*q.y+c*q.z);
    c=cos(a.y); s=sin(a.y); return vec3(c*q.x+s*q.z,q.y,c*q.z-s*q.x);
}

void vertex() {
    if(cellar>.5 && cellar<1.5) VERTEX.y+=.022*sin(TIME*1.85)*smoothstep(1.15,1.9,VERTEX.y);
    float code=floor(UV2.y*.5+.001);
    wear=UV2.y-code*2.;
    if(code>63.5) { code-=64.; VERTEX.x*=skull.x*mix(1.,skull.y,smoothstep(-.0024,.068,VERTEX.y)); }
    spot=VERTEX;
    // The far joint first, so the near one carries it along.
    if(fold_dir1.w>0.) { vec2 a=fold_turn1*smoothstep(0.,fold_dir1.w,dot(VERTEX-fold_at1,fold_dir1.xyz)); VERTEX=fold_at1+swing(VERTEX-fold_at1,a); NORMAL=swing(NORMAL,a); }
    if(fold_dir0.w>0.) { vec2 a=fold_turn0*smoothstep(0.,fold_dir0.w,dot(spot-fold_at0,fold_dir0.xyz)); VERTEX=fold_at0+swing(VERTEX-fold_at0,a); NORMAL=swing(NORMAL,a); }
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    facing_out=MODEL_NORMAL_MATRIX*NORMAL;
    slot=floor(code/8.+.01);
    grain=code-slot*8.;
    if(slot>.5 && slot<1.5 && grain<.5 && hide>.5) grain=hide<1.5?5.:hide<2.5?6.:0.;
}

float hash(vec3 p) {
    p=fract(p*vec3(.1031,.1030,.0973));
    p+=dot(p,p.yzx+33.33);
    return fract((p.x+p.y)*p.z);
}
float noise(vec3 p) {
    vec3 i=floor(p),f=fract(p); f=f*f*(3.-2.*f); i+=57.;
    return mix(mix(mix(hash(i),hash(i+vec3(1,0,0)),f.x),mix(hash(i+vec3(0,1,0)),hash(i+vec3(1,1,0)),f.x),f.y),
        mix(mix(hash(i+vec3(0,0,1)),hash(i+vec3(1,0,1)),f.x),mix(hash(i+vec3(0,1,1)),hash(i+vec3(1,1,1)),f.x),f.y),f.z);
}

// ---- crests, drawn as signed distances in a square from -1 to 1 -------------
float seg(vec2 p,vec2 a,vec2 b) { vec2 d=b-a; return length(p-a-d*clamp(dot(p-a,d)/dot(d,d),0.,1.)); }
float slab(vec2 p,vec2 c,vec2 h) { vec2 d=abs(p-c)-h; return max(d.x,d.y); }
// A blade from a to b, w wide at a, to a point.
float blade(vec2 p,vec2 a,vec2 b,float w) { vec2 d=b-a; float l=length(d); d/=l; p-=a; float t=dot(p,d); return max(abs(dot(p,vec2(-d.y,d.x)))-w*min(1.,(l-t)/(l*.28)),-t); }
float moon(vec2 p,vec2 c,float r,vec2 o,float q) { return max(length(p-c)-r,q-length(p-o)); }
float emblem(vec2 q,int who) {
    vec2 m=vec2(abs(q.x),q.y); float d=9.;
    if(who==0) {             // a dagger in a waning moon
        d=min(blade(q,vec2(0.,.34),vec2(0.,-.92),.105),slab(q,vec2(0.,.38),vec2(.30,.055)));
        d=min(d,min(slab(q,vec2(0.,.58),vec2(.05,.18)),length(q-vec2(0.,.82))-.10));
        d=min(d,moon(q,vec2(0.,-.05),.86,vec2(0.,.17),.80));
    } else if(who==1) {      // the sun
        float a=atan(q.x,q.y),r=length(q),k=6.2831853/16.; float i=floor(a/k+.5); a-=i*k; float far=mod(i,2.)<.5?1.:.76;
        d=max(abs(a)*r-.125*clamp((far-r)/(far-.44),0.,1.),max(.50-r,r-far));
        d=min(d,min(abs(r-.40)-.045,r-.24));
    } else if(who==2) {      // a trident
        d=min(slab(q,vec2(0.,-.40),vec2(.05,.54)),blade(q,vec2(0.,.12),vec2(0.,.98),.10));
        d=min(d,max(abs(length(m-vec2(0.,.42))-.46)-.055,m.y-.42)); d=min(d,blade(m,vec2(.46,.36),vec2(.50,.94),.085));
        d=min(d,min(seg(m,vec2(.0,-.34),vec2(.20,-.20))-.045,seg(m,vec2(.0,-.52),vec2(.20,-.38))-.045));
    } else if(who==3) {      // a skull over crossed bones
        d=min(length((m-vec2(0.,.26))*vec2(.96,1.))-.50,slab(q,vec2(0.,-.24),vec2(.27,.15)));
        d=max(d,.150-length((m-vec2(.215,.20))*vec2(1.,1.15))); d=max(d,-blade(q,vec2(0.,-.10),vec2(0.,.10),.085));
        d=max(d,-(abs(mod(q.x+.09,.18)-.09)-.018)*step(q.y,-.20)-9.*step(-.20,q.y));
        float b=min(seg(m,vec2(0.,-.62),vec2(.62,-.34)),seg(m,vec2(0.,-.62),vec2(.62,-.90)))-.055;
        b=min(b,min(length(m-vec2(.66,-.27)),length(m-vec2(.72,-.40)))-.10); b=min(b,min(length(m-vec2(.66,-.97)),length(m-vec2(.72,-.84)))-.10);
        d=min(d,max(b,.40-abs(q.y-.02)));
    } else if(who==4) {      // crossed sabres
        d=min(blade(m,vec2(-.40,-.44),vec2(.66,.94),.095),seg(m,vec2(-.44,-.48),vec2(-.62,-.72))-.05);
        d=min(d,blade(vec2(-m.x,m.y),vec2(-.40,-.44),vec2(.66,.94),.095)); d=min(d,seg(m,vec2(.44,-.48),vec2(.62,-.72))-.05);
        d=min(d,seg(m,vec2(.26,-.52),vec2(.58,-.30))-.052); d=min(d,length(m-vec2(.66,-.78))-.09);
    } else if(who==5) {      // a lily
        d=max(length(vec2(m.x+.42,q.y-.36))-.66,-9.); d=max(d,-.40-q.y+.0);
        d=min(d,moon(m,vec2(.44,.20),.36,vec2(.52,.02),.30)); d=min(d,length(m-vec2(.70,.04))-.075);
        d=min(d,slab(q,vec2(0.,-.24),vec2(.40,.065))); d=min(d,blade(q,vec2(0.,-.28),vec2(0.,-.96),.15)); d=min(d,blade(m,vec2(.10,-.30),vec2(.52,-.74),.085));
    } else if(who==6) {      // a double axe
        d=slab(q,vec2(0.,-.05),vec2(.055,.92));
        float w=mix(.17,.60,smoothstep(.05,.74,m.x)); d=min(d,max(abs(q.y-.36)-w,max(length(m-vec2(.10,.36))-.68,-m.x)));
    } else {                 // the eye in the star
        float a=atan(q.x,q.y),r=length(q),k=6.2831853/8.; float i=floor(a/k+.5); a-=i*k; float far=mod(i,2.)<.5?1.:.72;
        d=max(abs(a)*r-.17*clamp((far-r)/(far-.40),0.,1.),max(.50-r,r-far));
        float e=max(length(m-vec2(0.,-.30))-.52,length(m-vec2(0.,.30))-.52); d=min(d,max(e,-(e+.075))); d=min(d,length(q)-.105);
    }
    return d;
}

void fragment() {
    vec3 n=normalize(facing_out);
    vec3 eye=normalize(CAMERA_POSITION_WORLD-world);
    if(dot(n,eye)<-.3) n=-n;
    vec3 paint=COLOR.rgb;
    if(slot>3.5) paint*=2.*tone_eye; else if(slot>2.5) paint*=2.*tone_hair; else if(slot>1.5) paint*=2.*tone_cloth; else if(slot>.5) paint*=2.*tone_skin;
    {   // Dyes are worn: a pure hue is pulled towards its own grey, cloth most of all.
        float top=max(paint.r,max(paint.g,paint.b)),low=min(paint.r,min(paint.g,paint.b)),pure=smoothstep(.45,.92,(top-low)/max(top,.001));
        float worn=(slot>1.5 && slot<2.5) || (grain>.5 && grain<1.5) || grain>6.5?.42:slot>.5 && slot<1.5?.16:slot>2.5 || (grain>2.5 && grain<3.5)?0.:.14;
        paint=mix(paint,vec3(.42*dot(paint,vec3(.30,.55,.15))),worn*pure);
    }
    float metal=UV.x*(1.-stone), gloss=mix(UV.y,.08,stone), ao=COLOR.a;
    paint=mix(paint,vec3(.40,.385,.40)*(.7+.6*dot(paint,vec3(.3,.55,.15))),stone);
    // Fades fine strokes before they shimmer at arena distance.
    float px=length(fwidth(spot));
    float fine=1.-smoothstep(.004,.013,px);

    float wash=noise(spot*9.);
    float stroke=noise(spot*vec3(52.,17.,52.)+wash*3.)*.65+noise(spot*vec3(120.,44.,120.))*.35;
    wash=mix(wash,.62,.80*clean); stroke=mix(stroke,.56,.86*clean);
    float h=0.;
    if(grain>2.5 && grain<3.5) h=noise(spot*42.)*.8+noise(spot*vec3(170.,30.,170.))*.2;
    else if(grain>1.5 && grain<2.5) h=noise(spot*150.)*.8;
    else if(grain>.5 && grain<1.5) h=noise(spot*vec3(210.,90.,210.))*.55;
    else if(grain>4.5 && grain<5.5) h=noise(spot*vec3(150.,26.,150.)+wash*4.)*1.1;
    else if(grain>5.5) {
        vec2 q=vec2(atan(spot.x,spot.z)*9.,spot.y*46.); q.x+=.5*mod(floor(q.y),2.);
        vec2 e=fract(q)-.5; h=(1.-smoothstep(.2,.62,length(e*vec2(1.,.9))))*.9;
    }
    // Relief from the same strokes.
    vec3 dx=dFdx(world),dy=dFdy(world);
    vec3 r1=cross(dy,n),r2=cross(n,dx);
    float det=dot(dx,r1);
    vec3 grad=sign(det)*(dFdx(h)*r1+dFdy(h)*r2);
    n=normalize(abs(det)*n-grad*.0032*fine*(1.-.75*clean));

    if(grain>6.5) {
        // Figured cape: a faint lattice in the weave, and the crest of the class in brass thread.
        vec2 at=crest==6?vec2(0.,-.40):vec2(0.,-.56); float size=crest==6?.155:.205,soft=px/size;
        vec2 q=(spot.xy-at)/size; float d=emblem(q,crest)*.85;
        vec2 cell=vec2(spot.x+spot.y*.62,spot.x-spot.y*.62)*13.; vec2 e=abs(fract(cell)-.5);
        float web=1.-smoothstep(.0,.05,.5-max(e.x,e.y)),bud=1.-smoothstep(.05,.09,length(e)); float near=1.-smoothstep(.006,.016,px);
        paint*=1.+.20*max(web,bud)*near*smoothstep(.02,.12,d);
        float line=1.-smoothstep(-soft,soft,d-.085),fill=1.-smoothstep(-soft,soft,d);
        float raised=clamp((emblem(q+vec2(-.035,.045),crest)*.85-d)*9.,-1.,1.);
        float thread=.93+.12*sin((spot.x+spot.y)*900.)*(1.-smoothstep(.0008,.0025,px));
        paint=mix(paint,paint*.34,line*.85);
        paint=mix(paint,vec3(.74,.50,.21)*thread*(1.+.34*raised),fill*.94);
    }

    // Painted colour: washes, brush strokes, cool dirt in the recesses, chipped bright edges.
    vec3 base=paint;
    // Bare skin keeps clean, even colour; the brush shows on fur, cloth and stone.
    float flesh=slot>.5 && slot<1.5 && hide<.5?1.-stone:0.;
    base*=mix(vec3(.84,.82,.88),vec3(1.09,1.07,1.02),mix(smoothstep(.2,.8,wash),.62,flesh*.85));
    base*=mix(vec3(1.),mix(vec3(.80,.79,.84),vec3(1.16,1.15,1.11),smoothstep(.25,.75,stroke)),(.35+.65*fine)*(1.-.88*flesh));
    float cavity=smoothstep(.12,.82,ao);
    if(slot>.5 && slot<1.5) cavity=mix(cavity,1.,.38+.45*flesh);
    base*=mix(mix(vec3(.30,.20,.29),vec3(.52,.24,.22),flesh),vec3(1.),cavity);
    base*=mix(mix(vec3(.68,.64,.76),vec3(.93,.80,.80),flesh),vec3(1.10,1.07,1.),normalize(facing_out).y*.5+.5);
    float chip=wear*smoothstep(.3,.62,stroke+.12)*cavity;
    base=mix(base,paint*1.5+.09,chip*(.34+.42*metal));
    if(clean>.5) {
        // Full colour, a slow painted fade to the feet, dark seams and one bright line on every edge.
        base=mix(vec3(dot(base,vec3(.3,.59,.11))),base,cellar>.5?.84:1.15)*(cellar>.5?.89:mix(.76,.98,smoothstep(.0,1.6,world.y)));
        base*=mix(vec3(.42,.36,.50),vec3(1.),smoothstep(.25,.70,ao));
        base=mix(base,min(paint*1.28+.03,vec3(.68)),smoothstep(.18,.5,wear)*cavity*(1.-flesh)*(cellar>.5?.38:.75));
    }

    vec3 key=normalize(vec3(-.39,.81,.55));
    vec3 furnace=normalize(vec3(.84,.22,-.42));
    float lit=dot(n,key);
    float diffuse=mix(clamp(lit*.6+.4,0.,1.),smoothstep(-.12,.72,lit),mix(.62,.25,flesh));
    float bounce=max(dot(n,furnace),0.);
    vec3 hemi=mix(vec3(.30,.23,.30),vec3(.42,.43,.52),n.y*.5+.5);
    vec3 c=base*(hemi+diffuse*vec3(.90,.84,.73)+bounce*vec3(.42,.22,.09));
    if(clean>.5) c=base*(mix(vec3(.34,.32,.38),vec3(.52,.56,.66),n.y*.5+.5)+smoothstep(-.10,mix(.55,.80,flesh),lit)*vec3(.80,.75,.64)*(1.-.15*flesh)+bounce*vec3(.16,.12,.08));
    if(cellar>.5) {
        vec3 lamp=normalize(vec3(0.,2.96,-3.1)-world);
        vec3 side=vec3(world.x<0.?-1.:1.,1.,1.);
        vec3 near=vec3(1.5,1.5,-3.45)-vec3(abs(world.x),world.yz);
        vec3 far=vec3(-1.5,1.5,-3.45)-vec3(abs(world.x),world.yz);
        vec3 m=n*side;
        float glow=(max(dot(m,normalize(near)),0.)/(1.+.8*dot(near,near))+max(dot(m,normalize(far)),0.)/(1.+.8*dot(far,far)))*(.98+.05*sin(TIME*14.1)+.03*sin(TIME*8.7));
        float back=max(dot(n,normalize(vec3(0.,2.2,-5.6)-world)),0.);
        c=base*(mix(vec3(.19,.15,.19),vec3(.23,.24,.32),n.y*.5+.5)+vec3(1.,.83,.64)*.70*smoothstep(-.1,.9,dot(n,lamp))
            +vec3(1.,.64,.38)*1.0*glow+vec3(.9,.09,.03)*.7*back);
        // Things for sale get a lantern of their own from the middle of the room.
        if(cellar>1.5) c+=base*vec3(1.,.82,.62)*.18*max(dot(n,normalize(vec3(.4,2.2,1.4)-world)),0.);
    }
    // Metal mirrors a tiny painted arena: warm sand, bright horizon, cool sky.
    vec3 r=reflect(-eye,n);
    float sharp=mix(.45,.13,gloss);
    vec3 env=mix(vec3(.20,.13,.11),vec3(.46,.50,.58),smoothstep(-sharp,sharp,r.y-.02));
    env=mix(env,mix(vec3(.27,.25,.28),vec3(.52,.55,.63),smoothstep(-sharp,sharp,r.y-.02)),clean);
    env+=vec3(.20,.18,.15)*smoothstep(.55,.99,dot(r,key));
    env+=vec3(.24,.12,.05)*smoothstep(.4,1.,dot(r,furnace));
    c=mix(c,c*.46+base*env*1.25,metal*.85);
    vec3 half_way=normalize(eye+key);
    c+=mix(vec3(.9,.86,.8),paint*1.7+.12,metal)*pow(max(dot(n,half_way),0.),mix(9.,64.,gloss))*(.02+.10*gloss*metal+.02*gloss)*cavity;
    float rim=pow(1.-max(dot(n,eye),0.),3.2)*cavity;
    if(cellar>.5) c+=pow(1.-max(dot(n,eye),0.),2.4)*cavity*vec3(.26,.05,.025)*(.35+base);
    else {
        // A cool line of light down the outline lifts each figure off the ground.
        float edge=pow(1.-max(dot(n,eye),0.),3.4)*mix(.55,1.,cavity);
        c+=edge*(vec3(.34,.39,.50)*smoothstep(-.55,.5,n.y)+vec3(.46,.24,.10)*bounce)*(.45+.6*base);
    }
    c*=.86+.16*smoothstep(0.,1.3,world.y);
    if(cellar<.5) {
        // The arena finish: light and shade painted on by hand. No mirror, no plastic sheen:
        // inked creases, dark bellies, broken light edges, brass instead of lemon gold.
        float blot=mix(.5,noise(spot*8.)*.6+noise(spot*17.+3.)*.4,1.-smoothstep(.035,.10,px));
        // Cloth is painted along its fall, plate and skin in broad patches.
        if((grain>.5 && grain<1.5) || grain>6.5) blot=mix(.5,noise(spot*vec3(24.,2.6,24.))*.65+noise(spot*vec3(58.,5.,58.)+3.)*.35,1.-smoothstep(.02,.07,px));
        float brass=metal*smoothstep(.12,.34,min(paint.r,paint.g)-paint.b)*step(paint.g,paint.r)*(1.-gilt);
        vec3 dye=paint*mix(vec3(1.),vec3(.84,.70,.80),brass);
        vec3 own=normalize(n*MODEL_NORMAL_MATRIX);
        float high=mix(n.y,own.y,drawn),sun=mix(lit,.76*own.y+.62*(own.z<0.?-.82*own.z:own.z)-.10*own.x,drawn);
        float up=high*.5+.5,day=smoothstep(mix(-.12,-.20,flesh),mix(.36,.48,flesh),sun+(blot-.5)*.34);
        vec3 crease=mix(mix(vec3(.27,.23,.32),vec3(.44,.25,.22),flesh),vec3(1.),smoothstep(.20,mix(.76,.60,flesh),ao));
        vec3 cloth=dye*mix(mix(vec3(.36,.34,.44),vec3(.45,.33,.35),flesh),vec3(1.10,1.05,.96),day)*mix(.76,1.12,up)*(1.+(blot-.5)*mix(.46,.26,flesh));
        // Round plate reads by a clear turn from light to shade: a lit crown, a dark core below it, sand light under that.
        float polish=high*.50+sun*.45+(blot-.5)*.26,crown=smoothstep(mix(.05,.16,drawn),mix(.80,.98,drawn),polish);
        // Shade stays dark and neutral: a pale or bluish one looks like a milky filter over the picture.
        vec3 plate=dye*(mix(mix(vec3(.25,.26,.35),vec3(.155,.150,.180),drawn),mix(vec3(1.05,1.04,1.02),vec3(1.,.97,.92),drawn),crown)+vec3(.26,.25,.22)*smoothstep(mix(.56,.74,drawn),mix(.84,.98,drawn),polish)+vec3(.24,.19,.14)*mix(1.,.62,drawn)*smoothstep(-.12,-.70,polish));
        // Iron, not silver: only the crown of a plate may come near white.
        { vec3 iron=dye*(mix(vec3(.215,.210,.235),vec3(.66,.645,.625),smoothstep(-.05,.86,polish))+vec3(.20,.195,.175)*smoothstep(.80,1.,polish)+vec3(.12,.095,.07)*smoothstep(-.12,-.70,polish)); plate=mix(plate,iron,drawn*(1.-brass)*(1.-gilt)); }
        c=mix(cloth,plate,metal*.92)*crease;
        // Ink the darks again, so a figure stands clear of the floor.
        { float g=max(dot(c,vec3(.3,.59,.11)),.001); c*=mix(1.,mix(pow(min(g/.22,1.),.22),1.,step(.22,g)),drawn*(1.-.6*flesh)); }
        c=mix(c,min(dye*mix(1.36,.70,drawn*metal*(1.-brass))+mix(.06,.015,drawn*metal),vec3(.72)),smoothstep(.25,.62,wear)*smoothstep(.35,.75,ao)*(1.-flesh)*mix(.34,.72,day));
        c+=dye*bounce*vec3(.20,.13,.07);
        c*=mix(vec3(.66,.64,.72),vec3(1.),max(gilt,smoothstep(0.,1.5,world.y)));
        c+=pow(1.-max(dot(n,eye),0.),4.)*smoothstep(.4,.8,ao)*vec3(.05,.06,.08)*(.4+dye);
        c=max(mix(vec3(dot(c,vec3(.3,.59,.11))),c,1.16),vec3(0.));
    }
    // Clear air: sink the shadows and lift the lit planes, so figures never look milky.
    if(cellar<-1.) { float g=dot(c,vec3(.3,.59,.11)); float d=.34*pow(max(g,0.)/.34,1.22),l=1.-.66*pow(max(1.-g,0.)/.66,1.28); c*=mix(d,l,step(.34,g))/max(g,.001); c=max(mix(vec3(dot(c,vec3(.3,.59,.11))),c,1.10),vec3(0.)); }
    // Shoulder the brightest values so plate never burns out to white.
    c=mix(c,.50+.25*(1.-exp(-(c-.50)/.25)),step(.50,c));
    if(cellar>.5 && cellar<1.5 && spot.z>-4.75 && spot.z<-4.07)
        c*=mix(.05,1.,smoothstep(.8,1.,length(vec2(spot.x/.41,(spot.y-2.13)/.47))));
    if(grain>3.5 && grain<4.5) {
        // Only the ember eyes light this face; the jaw catches a breath of candle.
        c*=vec3(1.25,.72,.5)*mix(.065,.012,smoothstep(1.84,2.06,spot.y));
        float ember=length(vec3(abs(spot.x)-.116,spot.y-2.175,(spot.z+4.08)*.6));
        c+=vec3(.42,.035,.012)*exp(-ember*ember*260.)*(.35+.65*cavity);
    }
    // Lit gems and embers: a hot heart, darker cut edges, one hard glint.
    float face_on=max(dot(n,eye),0.);
    c=mix(c,paint*(.5+.85*pow(face_on,1.6)*(.75+.4*wash))+.03+paint*rim*.25,max(UV2.x,slot>3.5?.42*eye_glow:0.));
    c+=reaction.y*(vec3(.12,.105,.06)+rim*vec3(.5,.44,.24));
    c+=reaction.z*vec3(1.,.42,.06)*(.09+.75*rim);
    // A blow lights the outline and heats the paint, without hiding the figure.
    c=mix(c,c*vec3(1.20,.92,.88)+vec3(.08,.008,.0),reaction.x*.8)+reaction.x*rim*vec3(.45,.17,.08);
    if(!OUTPUT_IS_SRGB) c=pow(max(c,vec3(0.)),vec3(2.2));
    ALBEDO=c;
}
