shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;
uniform vec4 ring:source_color;
uniform vec2 extent;
varying vec2 arena_pos;
void vertex(){
 arena_pos=(MODEL_MATRIX*vec4(VERTEX,1.)).xz/extent;
}
void fragment(){
 if(length(arena_pos)>1.0){discard;}
 float r=length((UV-.5)*2.);
 float a=.75*(1.-smoothstep(.3,.89,r));
 float glow=exp(-16.*abs(r-.73))*ring.a;
 float line=1.-smoothstep(.025,.05,abs(r-.73));
 ALBEDO=mix(vec3(.105,.036,.07),ring.rgb+vec3(.23*line),min(1.,glow+line*ring.a));
 ALPHA=max(a,min(1.,glow*1.48+line*ring.a));
}
