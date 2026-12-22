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
    vec3 deep=mix(vec3(.020,.022,.040),vec3(.055,.045,.075),mist);
    deep+=vec3(.55,.13,.025)*vein*(.35+.65*pnoise(p.xz*.7-TIME*.12))*.55;
    vec3 c=deep;
    if (UV.x<1.) {
        vec3 eye=normalize(CAMERA_POSITION_WORLD-p),dx=dFdx(p),dy=dFdy(p);
        vec3 n=normalize(cross(dx,dy)); if(dot(n,eye)<0.) n=-n;
        float drop=max(.0,-p.y),outer=step(1.05,length(p.xz/extent));
        float wash=pcloud(q*vec2(1.3,.7)),stroke=pstroke(vec2(q.x*2.4,q.y*1.1));
        float cleft=pcrack(vec2(q.x*1.5,q.y*.55)+wash*.4);
        n=prelief(n,dx,dy,stroke*.05+smoothstep(0.,.16,cleft)*.06,1.);
        float gray=dot(COLOR.rgb,vec3(.33,.49,.18));
        vec3 stone=gray*mix(vec3(.62,.62,.82),vec3(1.12,.96,.78),smoothstep(.3,.7,wash))*mix(.65,1.3,stroke)*mix(.42,1.,smoothstep(0.,.07,cleft));
        float key=smoothstep(-.1,.8,dot(n,normalize(vec3(-.39,.6,.7))));
        vec3 light=vec3(.38,.38,.52)+key*vec3(.95,.86,.74);
        float shadow=exp(-drop*(.95+.7*outer));
        c=stone*light*shadow*1.5;
        // Ember light climbs the lower rock, fog swallows its foot.
        c+=stone*vec3(1.5,.42,.10)*smoothstep(.6,3.2,drop)*(.4+.6*max(-n.y*.5+.5,0.))*.8;
        c=mix(c,deep,smoothstep(1.4,4.,drop)*.8);
        c+=pow(1.-max(dot(n,eye),0.),3.)*vec3(.08,.09,.13)*shadow;
    }
    c=pshoulder(c);
    if (!OUTPUT_IS_SRGB) c=pow(max(c,vec3(.0)),vec3(2.2));
    ALBEDO=c;
}
