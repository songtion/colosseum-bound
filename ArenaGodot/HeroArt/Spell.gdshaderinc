
// Every transient effect: strokes, orbs, smoke, shockwaves and blade arcs.
// COLOR tint. UV shape space. UV2 kind, seed.
// 0 wash, 1 stroke, 2 mote, 3 smoke, 4 shockwave, 5 blade arc, 6 star, 7 wire.
uniform float clock=0.;
varying vec3 world;
varying flat float kind;
varying flat float seed;

void vertex() {
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    kind=UV2.x; seed=UV2.y;
}
float hash(vec2 p){ vec3 q=fract(vec3(p.xyx)*.1031); q+=dot(q,q.yzx+33.33); return fract((q.x+q.y)*q.z); }
float noise(vec2 p){ vec2 i=floor(p),f=fract(p); f=f*f*(3.-2.*f); return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y); }
float cloud(vec2 p){ return noise(p)*.55+noise(p*2.13+7.)*.3+noise(p*4.7+3.)*.15; }

void fragment() {
    vec3 c=COLOR.rgb; float a=COLOR.a;
    // Bright paints burn and add light; dull ones (blood, stone, smoke) cover.
    float top=max(c.r,max(c.g,c.b));
    float heat=smoothstep(.72,.9,top);
    float core=0.;
    if(kind<.5) {
        float n=cloud(world.xz*3.1+world.y*1.7);
        a*=mix(1.,smoothstep(.12,.7,n+a*.35),.6);
        c*=.82+.36*n;
        heat*=.45;
    }
    else if(kind<1.5) {
        float x=UV.x,y=abs(UV.y);
        float w=smoothstep(0.,.75,x)*(1.-smoothstep(.86,1.,x)*.9)+.02;
        float body=1.-smoothstep(w*.55,w,y);
        float halo=exp(-3.5*y/w)*step(y,1.);
        float bristle=.72+.4*noise(vec2(x*7.+seed*9.,UV.y*5.+seed*31.));
        a*=mix(body*bristle,max(body*.7,halo),heat)*smoothstep(0.,.5,x);
        core=heat*(1.-smoothstep(0.,w*.42,y))*smoothstep(.3,.95,x);
        if(heat<.5) c*=mix(.62,1.35,smoothstep(.6,-.6,UV.y));
    }
    else if(kind<2.5) {
        float r=length(UV);
        float solid=1.-smoothstep(.55,.72,r);
        a*=mix(solid,max(solid*.75,exp(-r*r*5.)),heat)*(1.-smoothstep(.85,1.,r));
        core=heat*(1.-smoothstep(.1,.42,r));
        // Dull drops are little wet beads.
        vec3 n=vec3(UV*1.4,sqrt(max(0.,1.-min(1.,r*r*1.96))));
        float lit=dot(n,normalize(vec3(-.4,.75,.5)));
        c=mix(c*(.62+.6*max(lit,0.))+.5*pow(max(lit,0.),18.),c,heat);
    }
    else if(kind<3.5) {
        float r=length(UV);
        float n=cloud(UV*1.7+vec2(seed*17.,seed*5.-clock*.35));
        float edge=r+(.5-n)*.75;
        float s=1.-smoothstep(.42,.86,edge);
        a*=s*(1.-smoothstep(.86,1.,r));
        float lit=clamp(.55+.5*UV.y-.25*UV.x+(n-.5)*1.1,0.,1.);
        c*=mix(vec3(.5,.46,.55),vec3(1.32,1.27,1.18),lit);
        heat*=.4; core=0.;
    }
    else if(kind<4.5) {
        float y=UV.y; // 0 on the outer front, 1 inside
        float n=cloud(vec2(UV.x*2.2,y*1.3-clock*1.4)+seed*13.);
        float front=exp(-pow((y-.1)*13.,2.));
        float wake=(1.-y)*(1.-y)*smoothstep(.3,.75,n+.28*(1.-y));
        a*=clamp(front+wake*.8,0.,1.);
        core=heat*front*.75;
    }
    else if(kind<5.5) {
        float y=UV.y; // 0 at the cutting edge
        float n=noise(vec2(UV.x*3.+seed*7.,y*17.+seed*3.))*.6+noise(vec2(UV.x*9.,y*41.+seed))*.4;
        float edge=exp(-y*6.5);
        float streak=pow(1.-y,1.5)*smoothstep(.28,.8,n+.25*(1.-y));
        a=clamp(a*1.5,0.,1.)*clamp(edge*1.15+streak*1.05+.34*(1.-y),0.,1.);
        core=max(heat,.35)*edge*.9;
    }
    else if(kind<6.5) {
        vec2 p=UV; float r=length(p);
        float cross_flare=exp(-abs(p.x)*22.-abs(p.y)*2.6)+exp(-abs(p.y)*22.-abs(p.x)*2.6);
        vec2 q=vec2(p.x+p.y,p.x-p.y)*.707;
        cross_flare+=.5*(exp(-abs(q.x)*26.-abs(q.y)*5.)+exp(-abs(q.y)*26.-abs(q.x)*5.));
        float glow=exp(-r*r*9.);
        a*=clamp(glow+cross_flare,0.,1.)*(1.-smoothstep(.75,1.,r));
        core=smoothstep(.45,1.2,glow+cross_flare*.6);
        heat=max(heat,.8);
    }
    else {
        float y=abs(UV.y);
        float body=1.-smoothstep(.5,.95,y);
        a*=mix(body,max(body*.55,exp(-y*y*4.)),heat)*(1.-smoothstep(.9,1.,y));
        core=heat*(1.-smoothstep(.0,.5,y))*.8;
        if(heat<.5) c*=mix(.7,1.3,smoothstep(.7,-.7,UV.y));
    }
    // Hot hearts keep their colour instead of burning out to white.
    c=mix(c,mix(c,vec3(1.,.93,.74),.62),clamp(core,0.,1.)*.75)*.94;
    if(!OUTPUT_IS_SRGB) c=pow(max(c,vec3(0.)),vec3(2.2));
    a=clamp(a,0.,1.);
    ALBEDO=c;
    // Paint covers in the first pass, light is added in the second.
#ifdef LIGHT_PASS
    ALPHA=a*heat*.38;
#else
    ALPHA=a*mix(1.,.66,heat);
#endif
}
