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
 // A tight dark pool under the feet and a softer shadow thrown away from the skylight.
 vec2 q=(UV-.5)*2.;
 float under=1.-smoothstep(.22,.60,length(q*vec2(1.,.92)));
 float cast=1.-smoothstep(.25,.80,length((q-vec2(.26,-.16))*vec2(.95,1.35)));
 float a=1.-(1.-.80*under)*(1.-.48*cast);
 float glow=exp(-16.*abs(r-.73))*ring.a;
 float line=1.-smoothstep(.025,.05,abs(r-.73));
 ALBEDO=mix(vec3(.022,.012,.022),ring.rgb*.9+vec3(.08*line),min(1.,glow+line*ring.a));
 ALPHA=max(a,min(1.,glow*1.48+line*ring.a));
}
