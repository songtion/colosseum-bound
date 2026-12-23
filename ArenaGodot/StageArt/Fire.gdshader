shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, fog_disabled, depth_draw_never;
#include "res://HeroArt/Paint.gdshaderinc"
uniform sampler2D grain : repeat_enable, filter_linear;

void fragment() {
    float t = TIME+COLOR.r*23.;
    vec3 c;
    if (COLOR.b>.5) {
        // Moonlight falling through the vents, with dust turning in it.
        float beam=.2*pow(max(0.,1.-abs(UV.x)),1.8)*smoothstep(.0,.74,UV.y);
        beam*=.75+.5*pnoise(vec2(UV.x*4.,UV.y*2.-TIME*.05));
        c=vec3(.42,.58,.86)*beam;
    } else {
        float size=.9+.08*sin(6.5*t)+.05*sin(17.3*t);
        c=vec3(.95,.27,.045)*exp(-2.6*length(UV-vec2(.0,.34)))*size*.85;
        // Licking tongues: the shape leans and tears as it climbs.
        vec2 uv=UV; float h=clamp(uv.y+.08,0.,2.);
        uv.x+=(pnoise(vec2(uv.y*2.2-t*2.1,COLOR.r*40.))-.5)*.42*h;
        float tear=pnoise(vec2(uv.x*5.,uv.y*2.6-t*3.4))*.6+pnoise(vec2(uv.x*11.,uv.y*5.-t*5.6))*.4;
        float width=.42*smoothstep(-.12,.12,UV.y)*pow(max(0.,1.-h/1.45),.72);
        float body=width-abs(uv.x)-(1.-tear)*.24*h-.03;
        float flame=smoothstep(0.,.05,body);
        vec3 paint=mix(vec3(.86,.13,.02),vec3(1.,.46,.06),smoothstep(.02,.13,body));
        paint=mix(paint,vec3(.86,.58,.14),smoothstep(.12,.23,body+.07*(1.-h)));
        paint=mix(paint,vec3(.90,.70,.28),smoothstep(.24,.36,body+.1*(1.-h)));
        c=mix(c,paint,flame*step(-.12,UV.y));
        // Embers ride the draught.
        for(int i=0;i<7;i++){
            float s=float(i),life=fract(t*(.32+.05*s)+s*.37);
            vec2 at=vec2((phash(vec2(s,floor(t*(.32+.05*s)+s*.37)))-.5)*.7+.16*sin(life*9.+s),.3+life*1.6);
            c+=vec3(1.,.5,.12)*smoothstep(.035,.0,length((UV-at)*vec2(1.,.7)))*(1.-life)*1.3;
        }
    }
    if (!OUTPUT_IS_SRGB) c=pow(max(c,vec3(.0)),vec3(2.2));
    ALBEDO=c;
    ALPHA=1.;
}
