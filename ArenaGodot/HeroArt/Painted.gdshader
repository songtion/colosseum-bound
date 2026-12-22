shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;

// Hand-painted finish for code-sculpted fighters, without any texture files.
// COLOR rgb paint, a occlusion. UV metal, gloss. UV2 glow, wear + 2*grain.
uniform vec3 reaction;
// Shared bodies: skin (slot 1) and cloth (slot 2) are painted round mid grey and tinted here.
uniform vec3 tone_skin=vec3(.72,.5,.38);
uniform vec3 tone_cloth=vec3(.5,.2,.18);
// Skin surface: 0 flesh, 1 fur, 2 scales, 3 bone.
uniform float hide=0.;
// 1 in the debt cellar: candlelight from both sides, red glow behind, slow breathing.
uniform float cellar=0.;
// 1 turns any sculpt into weathered statuary.
uniform float stone=0.;
// Trial finish (--clean-look): broad even colour, crisp painted edges, neutral daylight.
uniform float clean=0.;
varying vec3 world;
varying vec3 spot;
varying vec3 facing_out;
varying flat float grain;
varying flat float slot;
varying float wear;

void vertex() {
    if(cellar>.5 && cellar<1.5) VERTEX.y+=.022*sin(TIME*1.85)*smoothstep(1.15,1.9,VERTEX.y);
    spot=VERTEX;
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    facing_out=MODEL_NORMAL_MATRIX*NORMAL;
    float code=floor(UV2.y*.5+.001);
    wear=UV2.y-code*2.;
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

void fragment() {
    vec3 n=normalize(facing_out);
    vec3 eye=normalize(CAMERA_POSITION_WORLD-world);
    if(dot(n,eye)<-.3) n=-n;
    vec3 paint=COLOR.rgb;
    if(slot>1.5) paint*=2.*tone_cloth; else if(slot>.5) paint*=2.*tone_skin;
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

    // Painted colour: washes, brush strokes, cool dirt in the recesses, chipped bright edges.
    vec3 base=paint;
    // Bare skin keeps clean, even colour; the brush shows on fur, cloth and stone.
    float flesh=slot>.5 && slot<1.5 && hide<.5?1.-stone:0.;
    base*=mix(vec3(.84,.82,.88),vec3(1.09,1.07,1.02),mix(smoothstep(.2,.8,wash),.62,flesh*.85));
    base*=mix(vec3(1.),mix(vec3(.80,.79,.84),vec3(1.16,1.15,1.11),smoothstep(.25,.75,stroke)),(.35+.65*fine)*(1.-.88*flesh));
    float cavity=smoothstep(.12,.82,ao);
    if(slot>.5 && slot<1.5) cavity=mix(cavity,1.,.38+.27*flesh);
    base*=mix(mix(vec3(.30,.20,.29),vec3(.52,.24,.22),flesh),vec3(1.),cavity);
    base*=mix(mix(vec3(.68,.64,.76),vec3(.93,.80,.80),flesh),vec3(1.10,1.07,1.),normalize(facing_out).y*.5+.5);
    float chip=wear*smoothstep(.3,.62,stroke+.12)*cavity;
    base=mix(base,paint*1.5+.09,chip*(.34+.42*metal));
    if(clean>.5) {
        // Full colour, a slow painted fade to the feet, dark seams and one bright line on every edge.
        base=mix(vec3(dot(base,vec3(.3,.59,.11))),base,1.32)*mix(.80,1.10,smoothstep(.1,1.7,spot.y));
        base*=mix(vec3(.42,.36,.50),vec3(1.),smoothstep(.25,.70,ao));
        base=mix(base,min(paint*1.75+.12,vec3(1.)),smoothstep(.18,.5,wear)*cavity*(1.-flesh)*.75);
    }

    vec3 key=normalize(vec3(-.39,.81,.55));
    vec3 furnace=normalize(vec3(.84,.22,-.42));
    float lit=dot(n,key);
    float diffuse=mix(clamp(lit*.6+.4,0.,1.),smoothstep(-.12,.72,lit),mix(.62,.25,flesh));
    float bounce=max(dot(n,furnace),0.);
    vec3 hemi=mix(vec3(.30,.23,.30),vec3(.42,.43,.52),n.y*.5+.5);
    vec3 c=base*(hemi+diffuse*vec3(.90,.84,.73)+bounce*vec3(.42,.22,.09));
    if(clean>.5) c=base*(mix(vec3(.38,.36,.42),vec3(.58,.62,.72),n.y*.5+.5)+smoothstep(-.10,.55,lit)*vec3(.86,.80,.68)+bounce*vec3(.16,.12,.08));
    if(cellar>.5) {
        vec3 lamp=normalize(vec3(0.,2.96,-3.1)-world);
        vec3 side=vec3(world.x<0.?-1.:1.,1.,1.);
        vec3 near=vec3(1.5,1.5,-3.45)-vec3(abs(world.x),world.yz);
        vec3 far=vec3(-1.5,1.5,-3.45)-vec3(abs(world.x),world.yz);
        vec3 m=n*side;
        float glow=(max(dot(m,normalize(near)),0.)/(1.+.8*dot(near,near))+max(dot(m,normalize(far)),0.)/(1.+.8*dot(far,far)))*(.98+.05*sin(TIME*14.1)+.03*sin(TIME*8.7));
        float back=max(dot(n,normalize(vec3(0.,2.2,-5.6)-world)),0.);
        c=base*(mix(vec3(.15,.09,.13),vec3(.17,.17,.24),n.y*.5+.5)+vec3(1.,.74,.47)*.8*smoothstep(-.1,.9,dot(n,lamp))
            +vec3(1.,.52,.2)*1.3*glow+vec3(.9,.09,.03)*.7*back);
        // Things for sale get a lantern of their own from the middle of the room.
        if(cellar>1.5) c+=base*vec3(1.,.72,.45)*.16*max(dot(n,normalize(vec3(.4,2.2,1.4)-world)),0.);
    }
    // Metal mirrors a tiny painted arena: warm sand, bright horizon, cool sky.
    vec3 r=reflect(-eye,n);
    float sharp=mix(.45,.13,gloss);
    vec3 env=mix(vec3(.20,.13,.11),vec3(.46,.50,.58),smoothstep(-sharp,sharp,r.y-.02));
    env=mix(env,mix(vec3(.34,.32,.36),vec3(.66,.70,.80),smoothstep(-sharp,sharp,r.y-.02)),clean);
    env+=vec3(1.05,.95,.78)*smoothstep(.72,.99,dot(r,key));
    env+=vec3(.62,.30,.11)*smoothstep(.5,1.,dot(r,furnace));
    c=mix(c,c*.46+base*env*1.25,metal*.85);
    vec3 half_way=normalize(eye+key);
    c+=mix(vec3(.9,.86,.8),paint*1.7+.12,metal)*pow(max(dot(n,half_way),0.),mix(9.,64.,gloss))*(.04+.7*gloss*metal+.12*gloss)*cavity;
    float rim=pow(1.-max(dot(n,eye),0.),3.2)*cavity;
    if(cellar>.5) c+=pow(1.-max(dot(n,eye),0.),2.4)*cavity*vec3(.55,.10,.05)*(.35+base);
    else c+=rim*(vec3(.30,.34,.44)*smoothstep(-.3,.7,n.y)+vec3(.55,.27,.10)*bounce)*(.4+.55*base);
    c*=.86+.16*smoothstep(0.,1.3,world.y);
    // Shoulder the brightest values so plate never burns out to white.
    c=mix(c,.62+.38*(1.-exp(-(c-.62)/.38)),step(.62,c));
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
    c=mix(c,paint*(.5+.85*pow(face_on,1.6)*(.75+.4*wash))+.06+vec3(.9,.8,.6)*pow(max(dot(n,half_way),0.),24.)*.55+paint*rim*.6,UV2.x);
    c+=reaction.y*(vec3(.12,.105,.06)+rim*vec3(.5,.44,.24));
    c+=reaction.z*vec3(1.,.42,.06)*(.09+.75*rim);
    // A blow lights the outline and heats the paint, without hiding the figure.
    c=mix(c,c*1.35+vec3(.42,.15,.08),reaction.x*.8)+reaction.x*rim*vec3(1.1,.6,.35);
    if(!OUTPUT_IS_SRGB) c=pow(max(c,vec3(0.)),vec3(2.2));
    ALBEDO=c;
}
