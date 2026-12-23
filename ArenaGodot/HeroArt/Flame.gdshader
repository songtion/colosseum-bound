shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled, depth_draw_never, blend_mix;
#include "res://HeroArt/Paint.gdshaderinc"
// A painted flame that turns to the viewer round its own upright axis.
// VERTEX foot of the flame, UV2.x height, UV2.y seed, UV corner (-1..1, 0..1).
varying float seed;
void vertex(){
    vec3 foot=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz; float tall=UV2.x*length(MODEL_MATRIX[1].xyz); seed=UV2.y;
    vec3 away=CAMERA_POSITION_WORLD-foot; away.y=0.; away=normalize(away+vec3(0.,0.,.0001));
    vec3 side=vec3(away.z,0.,-away.x);
    vec3 at=foot+side*UV.x*tall*.55+vec3(0.,(UV.y*1.25-.12)*tall,0.)+away*tall*.03;
    POSITION=PROJECTION_MATRIX*VIEW_MATRIX*vec4(at,1.);
}
void fragment(){
    float t=TIME*1.1+seed*23.; vec2 uv=vec2(UV.x*.62,UV.y*1.25-.12); float h=max(uv.y,0.);
    uv.x+=(pnoise(vec2(h*2.4-t*2.1,seed*40.))-.5)*.34*h;
    float tear=pnoise(vec2(uv.x*5.,uv.y*2.6-t*3.2))*.6+pnoise(vec2(uv.x*11.,uv.y*5.-t*5.2))*.4;
    float width=.27*smoothstep(-.12,.16,uv.y)*pow(max(0.,1.-h/1.08),.75);
    float body=width-abs(uv.x)-(1.-tear)*.19*h;
    float flame=smoothstep(0.,.035,body);
    vec3 c=mix(vec3(.86,.15,.02),vec3(1.,.48,.07),smoothstep(.01,.08,body));
    c=mix(c,vec3(.88,.62,.17),smoothstep(.07,.15,body+.05*(1.-h)));
    c=mix(c,vec3(.92,.74,.32),smoothstep(.15,.23,body+.07*(1.-h)));
    if(!OUTPUT_IS_SRGB) c=pow(c,vec3(2.2));
    ALBEDO=c; ALPHA=flame;
}
