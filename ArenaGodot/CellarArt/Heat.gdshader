shader_type spatial;
render_mode unshaded,cull_disabled,fog_disabled,depth_draw_never,blend_add;
void fragment(){
 float d=length(UV);
 ALBEDO=COLOR.rgb;
 ALPHA=(.47+.07*sin(TIME*11.+VERTEX.y*18.))*exp(-d*4.3)*smoothstep(0.,.15,1.-d);
}
