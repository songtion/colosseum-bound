shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;
#include "res://HeroArt/Paint.gdshaderinc"

uniform sampler2D grain : repeat_enable, filter_linear;
uniform vec2 extent;
varying vec3 p;

void vertex() { p=VERTEX; }

void fragment() {
    vec2 q=vec2(atan(p.x+.001,-p.z)*9.,-p.y);
    float mist=pcloud(p.xz*.16+vec2(TIME*.05,TIME*.03));
    // Far below, a slow river of embers under the fog.
    float vein=1.-smoothstep(.0,.09,pcrack(p.xz*.23+mist*.8));
    vec3 deep=mix(vec3(.018,.024,.030),vec3(.045,.052,.060),mist);
    deep+=vec3(.55,.13,.025)*vein*(.35+.65*pnoise(p.xz*.7-TIME*.12))*.55;
    vec3 c=deep;
    if (UV.x<1.) {
        vec3 eye=normalize(CAMERA_POSITION_WORLD-p),dx=dFdx(p),dy=dFdy(p);
        vec3 n=normalize(cross(dx,dy)); if(dot(n,eye)<0.) n=-n;
        float drop=max(.0,-p.y),outer=step(1.05,length(p.xz/extent));
        float wash=pcloud(q*vec2(1.3,.7)),stroke=mix(.5,pcloud(vec2(q.x*1.5,q.y*.9)+21.),.8);
        float px=.5*(fwidth(q.x)+fwidth(q.y)),cleft=pcrack(vec2(q.x*1.5,q.y*.55)+wash*.4);
        float gray=dot(COLOR.rgb,vec3(.33,.49,.18));
        vec3 stone=gray*mix(vec3(.72,.76,.82),vec3(1.02,.96,.86),smoothstep(.3,.7,wash))*mix(.86,1.14,stroke)*mix(.42,1.,smoothstep(-px*.4,.07+px,cleft));
        float key=smoothstep(-.1,.8,dot(n,normalize(vec3(-.39,.6,.7))));
        vec3 light=vec3(.46,.48,.64)+key*vec3(.95,.86,.74);
        float shadow=exp(-drop*(.95+.7*outer));
        c=stone*light*shadow*1.5;
        // Ember light climbs the lower rock, fog swallows its foot.
        c+=stone*vec3(.95,.34,.12)*smoothstep(.6,3.2,drop)*(.4+.6*max(-n.y*.5+.5,0.))*.8;
        c=mix(c,deep,smoothstep(1.4,4.,drop)*.8);
        c+=pow(1.-max(dot(n,eye),0.),3.)*vec3(.08,.09,.13)*shadow;
    }
    c=pshoulder(pvivid(c*.93,1.10));
    if (!OUTPUT_IS_SRGB) c=pow(max(c,vec3(.0)),vec3(2.2));
    ALBEDO=c;
}
