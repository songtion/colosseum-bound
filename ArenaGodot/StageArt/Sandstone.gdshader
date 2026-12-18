shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;

uniform sampler2D grain : repeat_enable, filter_linear;
uniform vec2 extent;
varying vec2 floor_pos;

void vertex() {
    floor_pos = VERTEX.xz;
}

float hash(vec2 p) {
    return texture(grain,(p + .5) / 256.).r - .5;
}

float band(float value, float radius, float width) {
    return 1.0 - smoothstep(width, width + .014, abs(value-radius));
}

// Fold an angle onto one engraved spoke. All distances are world units.
vec2 fold_sector(float angle, float radius, float segments) {
    float sector = TAU / segments;
    float a = mod(angle + sector * .5, sector) - .5 * sector;
    return vec2(cos(a), abs(sin(a))) * radius;
}

// Bloody scuffs, dark near the pool with an uneven drag trail and scattered drops.
float stain(vec2 p, vec2 axis, float broken) {
    vec2 local = vec2(dot(p,axis),dot(p,vec2(-axis.y,axis.x)))/dot(axis,axis);
    float width = .39+.33*sin(local.x*5.)+broken*.49;
    float dragged = length(vec2(local.x*.56,local.y*2.71))-.74;
    float pool = length(vec2(local.x+.38,local.y*1.13))-.42;
    float splatter = min(pool,dragged+width*.28)+broken*.94;
    return 1.-smoothstep(-.05,.13,splatter);
}

// Broken lines of an eye scratched into the ground.
float mark(vec2 p, float noise) {
    float r = length(p);
    float a = atan(p.x+.0001,-p.y);
    float ink = band(r,3.29,.08)+band(r,3.58,.026);
    vec2 z = abs(p);
    ink += band(max(z.x*.54-.03,z.y*.51),.022,.014)*step(r,4.);
    ink += band(length(vec2(z.x,.68*z.y+2.23)),3.16,.079);
    ink += band(r,.96,.093) + band(r,.76,.028);
    ink += 1.-smoothstep(.22,.255,z.x+.34*z.y);
    vec2 notches = fold_sector(a,r,36.);
    ink += band(notches.y,0.,.014)*band(notches.x,3.39,.11);
    vec2 claw = fold_sector(a,r,8.);
    ink += band(claw.y,0.,.038)*band(claw.x,3.52,.57);
    ink += band(abs(claw.x-3.72)+claw.y*1.27,.38,.029);
    ink += band(length(claw-vec2(2.93,0.)),.12,.044);
    ink += band(z.x,0.,.056)*band(z.y,2.94,.99);
    ink += band(z.x,.37,.029)*band(z.y,2.66,.46);
    ink += band(z.y,0.,.033)*band(z.x,2.54,.46);
    return min(ink,1.)*clamp(.68+noise,0.,1.);
}

void fragment() {
    vec2 p = floor_pos;
    vec2 texel = floor(p * 40.) / 40.;
    vec3 grit = texture(grain,(texel*39.1)/256.).rgb - .5;
    vec3 wear = texture(grain,texel*.042).rgb - .5;
    vec3 mottling = texture(grain,texel*.012).rgb - .5;
    vec3 haze = texture(grain,p*.002).rgb - .5;
    float r = length(p);

    // Fractured ring of outer paving slabs surrounding a wet ash pit.
    vec2 oval = p/extent;
    float radial = length(oval);
    float bearing = atan(oval.x + .0001,-oval.y);
    float q = radial*8.7 + .031*grit.y + .041*wear.y + .034*mottling.x;
    float ring = floor(q/.87);
    float lanes = 6. * ring;
    float tile = (bearing / TAU) * lanes + hash(vec2(ring,3.)) * 2.;
    tile += (.027*wear.z + .034*grit.z);
    float seed = hash(vec2(mod(floor(tile), max(1.,lanes)),ring));
    float seams = min(.87*(.5-abs(fract(q/.87)-.5)),.5-abs(fract(tile)-.5));
    float masonry = smoothstep(2.4,4.6,r+1.2*mottling.y+.5*haze.g);
    float grout = 1. - smoothstep(.006,.05,seams);
    float edge = 1. - smoothstep(.034,.064,seams);
    float chipped = smoothstep(.32,.72,grit.r+.72*wear.r+.55*mottling.r);
    float rot = smoothstep(.13,.53,mottling.z+.45*wear.r+.62*haze.z);
    float shade = smoothstep(1.2,10.5,radial*8.15+.63*haze.x+.55*mottling.z);
    float dust = .066*haze.r+.11*mottling.r+.129*wear.g+.14*grit.r;
    vec3 c = mix(vec3(.54,.473,.391),vec3(.096,.099,.092),shade);
    c += dust + masonry*(.09*seed - .177*grout + .053*edge);
    c -= .173*chipped + .12*rot;
    // Cold patches of light coming in through broken grates.
    float slant = p.x-.31*p.y;
    float shutters = smoothstep(.25,.8,abs(cos(slant*2.7)));
    float shaft = exp(-.18*pow(abs(slant+4.),2.)) + exp(-.46*pow(abs(slant-4.2),2.));
    c += vec3(.09,.117,.118)*shaft*(.34+.66*shutters)*(1.-shade);
    float cracked = .61*mottling.r+.47*grit.r+.71*wear.g+.23*haze.y;
    float blood = stain(p-vec2(6.6,-.94),vec2(-1.15,-1.14),cracked);
    blood += stain(p-vec2(-5.9,.81),vec2(1.96,-.83),cracked);
    blood += stain(p-vec2(.73,5.44),vec2(-.89,.37),cracked);
    blood += stain(p-vec2(-1.01,-6.4),vec2(-.19,1.51),cracked);
    blood += stain(p-vec2(-7.9,-3.6),vec2(1.05,.24),cracked);
    blood += stain(p-vec2(4.09,2.49),vec2(.53,1.39),cracked);
    blood += stain(p-vec2(-3.8,3.61),vec2(-.33,-.61),cracked);
    float ink = mark(p+.056*wear.xy+.086*mottling.xy+.026*grit.xy,cracked);
    float stains = clamp(ink+.86*blood,.0,1.);
    vec3 clotted = vec3(.25,.041,.013)*(.94+cracked+.23*haze.y);
    c = mix(c,clotted*(1.-.68*shade),stains);

    // The fractured lip is defined in combat coordinates, independent of the
    // outer gallery. Irregular cracks split the final course of masonry.
    float rim=8.*(1.-radial);
    float ragged=rim+.052*cracked+.037*wear.b;
    float split=bearing*80./TAU+.04*wear.g+.073*mottling.z+.077*rim*sin(bearing*80.);
    float gap=.5-abs(fract(split)-.5);
    float slab=hash(vec2(mod(floor(split),80.),8.));
    float broken=1.-smoothstep(.005,.085,gap);
    float outer=1.-smoothstep(.55,.67,ragged);
    c=mix(c,vec3(.34,.317,.291)+.16*slab+.117*wear.b+dust-.267*broken,outer);
    c+=vec3(.294,.282,.254)*band(ragged,.535,.018)*(.49+cracked);
    c-=.15*band(ragged,.647,.026);
    c+=vec3(.165,.185,.193)*exp(-max(0.,ragged)*13.)*(.778+.62*cracked);
    c-=.11*broken*(1.-smoothstep(.055,.54+slab*.47,ragged));
    if (!OUTPUT_IS_SRGB) {
        c = pow(max(c,vec3(.0)),vec3(2.2));
    }
    ALBEDO = c;
}
