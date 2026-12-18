shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;

uniform sampler2D grain : repeat_enable, filter_linear;
uniform float bay_angle;
uniform vec3 gallery_scale;
uniform float frenzy = 0.;
varying vec3 p;
varying float crowd;

void vertex() {
    crowd = 0.;
    if (UV.x > 1.5) {
        crowd = 1.;
        VERTEX.y += .027*pow(.5+.5*sin(TIME*2.+UV.x*9.),3.);
        // When the gauge bursts every figure jumps and sways on its own beat.
        VERTEX.y += frenzy*.2*abs(sin(TIME*(9.+UV.x*.6)+UV.x*7.));
        VERTEX.x += frenzy*.06*sin(TIME*7.+UV.x*5.);
    }
    p = VERTEX/gallery_scale;
}

void fragment() {
    float a = abs(atan(p.x,-p.z));
    float d = length(p.xz);
    if (p.z>.0) {
        a=PI*.5+p.z/10.85;
        d=abs(p.x);
    }
    vec2 vp = vec2(a*d,p.y);
    vec2 q = floor(vp * 46.) / 46.;
    vec3 speckle = texture(grain,q*.178).rgb - .5;
    vec3 variation = texture(grain,q*.041).rgb - .5;
    vec3 smudges = texture(grain,q*.013).rgb - .5;
    vec3 c = COLOR.rgb;

    if (UV.y < -1.5) {
        // The spectators blink in pairs. Their masks hardly move.
        float blink = smoothstep(-.994,-.965,sin(TIME*1.2+UV.x*73.));
        c *= blink*(.86+.14*cos(UV.x*14.+TIME*2.2));
    } else if (UV.y > 1.5) {
        float heat = exp(-p.y*2.14);
        float flicker = .84+.13*sin(TIME*4.+p.x)+.26*variation.r+.19*speckle.b;
        c = vec3(.014,.011,.013) + vec3(.73,.13,.029)*heat*flicker;
        c *= .55+.45*abs(sin(p.x*1.14));
    } else {
        float r1 = mod(a+bay_angle*.5,2.*bay_angle)-bay_angle;
        vec2 da = vec2(cos(r1),sin(r1))*d;
        float light = length(vec3(da-vec2(10.,0.),p.y-1.21));
        float t = .89+.12*sin(6.*TIME+p.x)+.06*sin(13.*TIME-p.x);
        float heat = exp(-light*1.13)*t;
        float bleed = exp(-6.*abs(d-10.8))*exp(-2.*p.y);
        float wear = .41*speckle.x+.57*variation.g+.56*smudges.b;
        float chips = .38*smoothstep(.27,.75,variation.r+speckle.b);
        float water = texture(grain,q*vec2(.035,.003)).g;
        float grime = .41*smoothstep(.41,.82,water+.2*variation.r);
        float shadows = 1.-.45*smoothstep(1.2,3.9,p.y)+.17*sin(a*42.);
        float gray = dot(c,vec3(.28,.59,.13));
        float red = smoothstep(.26,.51,c.r-c.g);
        vec3 stone = mix(vec3(.37,.454,.482)*gray,c*vec3(.74,.38,.31),red);
        c = stone*shadows*(1.+wear-chips-grime);
        c += vec3(.011,.012,.014)+(.019*speckle.x+.016*variation.g);
        c += vec3(.99,.364,.061)*(heat+bleed*.44)*(.13+c*2.1);
    }
    c += crowd*frenzy*vec3(.32,.1,.025)*(.55+.45*sin(TIME*10.+UV.x*3.));
    if (!OUTPUT_IS_SRGB) {
        c = pow(max(c,vec3(.0)),vec3(2.2));
    }
    ALBEDO = c;
}
