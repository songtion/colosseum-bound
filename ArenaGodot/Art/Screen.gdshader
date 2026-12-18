shader_type canvas_item;
render_mode unshaded;
uniform sampler2D frame:hint_screen_texture,repeat_disable,filter_nearest;
uniform vec3 reward = vec3(0.);
float hash(vec2 p){vec3 a=fract(p.xyx*vec3(.1031,.1030,.0973));a+=dot(a,a.yzx+33.33);return fract((a.x+a.y)*a.z);}
void fragment(){
 vec2 p=SCREEN_UV-.5;
 vec3 c=texture(frame,SCREEN_UV).rgb;
 float g=dot(c,vec3(.25,.68,.07));
 float n=hash(floor(FRAGCOORD.xy*.83)+floor(TIME*13.));
 float grain=.037*(n-.5);
 c=mix(vec3(g)*vec3(1.08,.97,.87),c,.84);
 float v=1.-.28*smoothstep(.09,.52,dot(p,p));
 c*=v*(.982+.018*cos(FRAGCOORD.y*3.14159));
 // Warm the paid exchange and subdue the rest of the arena, leaving the
 // betting controls and ledger at their normal brightness.
 if (reward.z > .001 && UV.y > .075 && UV.y < .609) {
   float d=length((UV-reward.xy)*vec2(1.77778,1.0));
   float spot=1.-smoothstep(.11,.42,d);
   float band=smoothstep(.075,.115,UV.y)*(1.-smoothstep(.575,.609,UV.y));
   float strength=reward.z*band;
   c*=mix(vec3(1.),mix(vec3(.61,.59,.59),vec3(1.13,1.075,1.02),spot),strength);
   c+=vec3(.06,.03,.003)*strength*exp(-24.*abs(d-.235))*.36;
 }
 COLOR=vec4(c+grain,1.);
}
