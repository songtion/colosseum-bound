shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, fog_disabled, depth_draw_never;
uniform sampler2D grain : repeat_enable, filter_linear;

void fragment() {
    float t = TIME+COLOR.r*23.;
    vec2 uv = floor(UV*34.)/34.;
    vec3 c;
    if (COLOR.b>.5) {
        // Warm shafts high in the stands, fading as they reach the infield.
        float beam = .165*pow(max(0.,1.-abs(UV.x)),1.72);
        beam *= smoothstep(.0,.74,UV.y);
        c = vec3(.54,.74,.81)*beam;
    } else {
        // A soft aureole surrounds a sharper, stepped silhouette.
        float halo = length(UV-vec2(.0,.34));
        float size = .87+.142*sin(6.5*t)+.093*sin(17.3*t);
        c = vec3(.95,.21,.018)*exp(-2.5*halo)*size;
        vec2 coord = vec2(uv.x,uv.y-2.2*t);
        vec3 random = texture(grain,coord*.023).rgb;
        float shape = .36-abs(uv.x)-uv.y*.38+(random.r-.5)*.37;
        shape += .055*sin(uv.y*8.+11.*t) + .051*sin(uv.y*13.+8.*t);
        if (uv.y>-.04 && shape>.0 && uv.y<1.38) {
            c += vec3(.96,.119,.002);
            if (shape>.085) {
                c += vec3(.32,.27,.022);
            }
            if (shape>.18) {
                c += vec3(.36,.39,.21);
            }
        }
        // Floating cinders.
        vec2 p = floor(vec2(uv.x*19.,(UV.y-1.31*t)*17.));
        float probability = texture(grain,(p+.5)/256.).b;
        vec2 flame = vec2(uv.x+.18*sin(uv.y*6.+t),uv.y-.8);
        if (probability>.982+length(flame)*.011 && uv.y>.31) {
            c += vec3(.89,.31,.044);
        }
    }
    if (!OUTPUT_IS_SRGB) {
        c = pow(max(c,vec3(.0)),vec3(2.2));
    }
    ALBEDO = c;
    ALPHA = 1.;
}
