shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;

uniform sampler2D grain : repeat_enable, filter_linear;
uniform vec2 extent;
varying vec3 p;

void vertex() { p=VERTEX; }

void fragment() {
    vec2 q=vec2(atan(p.x+.001,-p.z)*9.,-p.y);
    vec2 s=floor(q*43.)/43.;
    vec3 flecks=texture(grain,s*.13).rgb-.5;
    vec3 wet=texture(grain,s*vec2(.031,.018)).rgb-.5;
    vec3 mist=texture(grain,p.xz*.0017+vec2(TIME*.00041,TIME*.00022)).rgb-.5;
    float strata=wet.r*.48+flecks.r*.27+mist.z*.48;
    vec3 c=vec3(.019,.026,.036)*(.76+mist.x+.42*mist.z);
    if (UV.x<1.) {
        float drop=max(.0,-p.y);
        float outer=step(1.05,length(p.xz/extent));
        float erosion=texture(grain,s*vec2(.014,.0028)).g;
        float shadow=exp(-drop*(1.69+.63*outer));
        float gray=dot(COLOR.rgb,vec3(.33,.49,.18));
        c+=vec3(.74,.81,.88)*gray*(.72+strata+.29*erosion)*shadow;
        c+=vec3(.042,.053,.069)*smoothstep(.24,1.,drop)*exp(-drop*.81)*(.65+mist.x);
    }
    if (!OUTPUT_IS_SRGB) c=pow(max(c,vec3(.0)),vec3(2.2));
    ALBEDO=c;
}
