shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;
#include "res://HeroArt/Paint.gdshaderinc"

uniform sampler2D grain : repeat_enable, filter_linear;
uniform float bay_angle;
uniform vec3 gallery_scale;
uniform float frenzy = 0.;
varying vec3 p;
varying vec3 world;
varying float crowd;

void vertex() {
    crowd = 0.;
    if (UV.x > 1.5) {
        crowd = 1.;
        VERTEX.y += .027*pow(.5+.5*sin(TIME*2.+UV.x*9.),3.);
        // When the gauge bursts every figure jumps and sways on its own beat.
        VERTEX.y += frenzy*.2*abs(sin(TIME*(9.+UV.x*.6)+UV.x*7.));
        VERTEX.x += frenzy*.06*sin(TIME*7.+UV.x*5.);
    }
    p = VERTEX/gallery_scale;
    world = VERTEX;
}

void fragment() {
    float a = abs(atan(p.x,-p.z));
    float d = length(p.xz);
    if (p.z>.0) { a=PI*.5+p.z/10.85; d=abs(p.x); }
    vec2 q = vec2(a*d,p.y);
    vec3 c = COLOR.rgb;
    vec3 eye=normalize(CAMERA_POSITION_WORLD-world);
    vec3 dx=dFdx(world),dy=dFdy(world);
    vec3 n=normalize(cross(dx,dy)); if(dot(n,eye)<0.) n=-n;

    if (UV.y < -1.5) {
        // The spectators blink in pairs. Their masks hardly move.
        float blink = smoothstep(-.994,-.965,sin(TIME*1.2+UV.x*73.));
        c *= 1.25*blink*(.86+.14*cos(UV.x*14.+TIME*2.2));
    } else if (UV.y > 1.5) {
        // The furnace corridor behind the bars.
        float smoke=pcloud(vec2(p.x*1.3+p.z,p.y*1.6-TIME*.5));
        float heat = exp(-p.y*1.5)*(.55+.9*smoke);
        float flicker = .86+.1*sin(TIME*4.+p.x)+.06*sin(TIME*11.+p.x*3.);
        c = vec3(.030,.014,.022) + mix(vec3(.62,.07,.02),vec3(1.,.42,.08),smoothstep(.45,1.1,heat))*heat*flicker;
    } else {
        float wash=pcloud(q*.9),stroke=mix(.5,pcloud(q*2.6+13.),.7);
        float px=length(fwidth(q)),near=1.-smoothstep(.006,.02,px);
        float gray=dot(c,vec3(.28,.59,.13));
        float red=smoothstep(.26,.51,c.r-c.g);
        float brass=smoothstep(.24,.36,c.r-c.b)*(1.-red)*smoothstep(.45,.7,c.r);
        // Weathered stone: cool faces, warm dust on ledges, moss and soot in the drips.
        float crack=pcrack(q*vec2(1.7,2.1)+wash*.5);
        float broken=(1.-smoothstep(.0,.035+px*1.2,crack))*(.04/(.04+px*.5))*smoothstep(.45,.7,pnoise(q*.8+4.));
        vec3 stone=gray*mix(vec3(.92,.95,1.0),vec3(1.10,1.05,.94),smoothstep(.25,.75,wash))*mix(1.,mix(.80,1.16,stroke),mix(.4,1.,near));
        stone*=1.-.55*broken;
        float drip=smoothstep(.5,.85,pnoise(vec2(q.x*5.,q.y*.45)))*smoothstep(3.4,1.,p.y);
        stone=mix(stone,stone*vec3(.42,.46,.36)+vec3(.0,.012,.0),drip*.28*(1.-crowd));
        stone+=vec3(.10,.085,.055)*max(n.y,0.)*(.6+.8*wash);
        vec3 cloth=c*vec3(1.05,.62,.62)*mix(.82,1.12,stroke)*mix(.85,1.1,wash);
        c=mix(stone,cloth,max(red,crowd*.85));
        c=mix(c,COLOR.rgb*mix(.82,1.2,stroke),brass);

        // Braziers on alternate piers, a cold sky from above, embers from the pit.
        float r1=mod(a+bay_angle*.5,2.*bay_angle)-bay_angle;
        vec2 da=vec2(cos(r1),sin(r1))*d;
        vec3 to=vec3(da-vec2(9.75,0.),p.y-1.35);
        float reach=length(to),t=.92+.08*sin(6.*TIME+floor(a/bay_angle)*3.)+.05*sin(13.*TIME-p.x);
        vec3 outward=normalize(vec3(p.x,0.,min(p.z,0.)-.001)),along=vec3(-outward.z,0.,outward.x);
        vec3 lamp=normalize(outward*to.x+along*to.y*(p.x<0.?-1.:1.)+vec3(0.,to.z,0.));
        float fire=t*exp(-reach*.95)*(.35+.9*max(dot(n,-lamp),0.));
        float depth=smoothstep(10.2,13.5,d);
        float key=max(dot(n,normalize(vec3(-.35,.8,.5))),0.);
        float high=smoothstep(1.1,4.4,p.y);
        vec3 light=mix(vec3(.34,.36,.42),vec3(.62,.66,.74),n.y*.5+.5)+smoothstep(.0,.7,key)*vec3(.70,.67,.58);
        light*=mix(1.,.55,high)*mix(1.,.85,depth);
        light+=vec3(1.25,.66,.26)*fire;
        // Hot breath of the gates on the reveals of each arch.
        float gate=mod(a+bay_angle*.5,bay_angle)-bay_angle*.5;
        light+=vec3(.70,.24,.07)*exp(-7.*abs(gate)*(1.+p.y*.3))*exp(-1.4*max(p.y,0.))*.45*t;
        light*=mix(.80,1.,smoothstep(-.1,.4,p.y));
        c=pvivid(c*light*mix(vec3(.92,.90,.87),vec3(1.0),max(red,brass)),1.0);
        float rim=pow(1.-max(dot(n,eye),0.),3.);
        c+=rim*vec3(.014,.017,.024)*(1.-high*.6);
        c+=brass*pow(max(dot(reflect(-eye,n),normalize(vec3(-.35,.8,.5))),0.),12.)*vec3(.18,.13,.06);
        c=mix(c,vec3(.050,.050,.095),depth*.30);
        c=mix(c,c*1.12,near);
    }
    c += crowd*frenzy*vec3(.32,.1,.025)*(.55+.45*sin(TIME*10.+UV.x*3.));
    c=pshoulder(pclear(pvivid(c,1.08)));
    if (!OUTPUT_IS_SRGB) c = pow(max(c,vec3(.0)),vec3(2.2));
    ALBEDO = c;
}
