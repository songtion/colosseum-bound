shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;
#include "res://HeroArt/Paint.gdshaderinc"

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
    vec3 world=vec3(p.x,0.,p.y),eye=normalize(CAMERA_POSITION_WORLD-world);
    float wash=pcloud(p*.55),broad=pcloud(p*.17+9.),stroke=pstroke(p*2.3),fine=pnoise(p*21.);
    float near=1.-smoothstep(.008,.03,length(fwidth(p)));
    float r = length(p);

    // Rings of worn slabs around a trampled sand pit.
    vec2 oval = p/extent;
    float radial = length(oval);
    float bearing = atan(oval.x + .0001,-oval.y);
    float q = radial*8.7 + .05*(pnoise(p*2.6)-.5) + .03*(pnoise(p*7.)-.5);
    float ring = floor(q/.87);
    float lanes = 6. * ring;
    float tile = (bearing / TAU) * lanes + hash(vec2(ring,3.)) * 2.;
    tile += .035*(pnoise(p*3.1+7.)-.5);
    float seed = hash(vec2(mod(floor(tile), max(1.,lanes)),ring));
    float seams = min(.87*(.5-abs(fract(q/.87)-.5)),(.5-abs(fract(tile)-.5))*TAU*r/max(1.,lanes));
    float masonry = smoothstep(1.9,3.4,r+1.5*(wash-.5));

    // The lip of the platform, defined in combat coordinates.
    float rim=8.*(1.-radial);
    float ragged=rim+.09*(wash-.5)+.05*(fine-.5);
    float split=bearing*80./TAU+.06*(pnoise(p*3.)-.5);
    float gap=(.5-abs(fract(split)-.5))*TAU*r/80.;
    float slab=hash(vec2(mod(floor(split),80.),8.));
    float outer=1.-smoothstep(.55,.60,ragged);
    seams=mix(seams,min(gap,abs(ragged-.575)),outer);
    seed=mix(seed,slab,outer);
    masonry=max(masonry,outer);

    // Height: pillowed slabs, chipped corners, a few cracked right through.
    float crack=pcrack(p*1.15+seed*7.+wash*.35);
    float split_stone=(1.-smoothstep(.0,.03,crack))*step(.12,seed+(broad-.5)*.6)*masonry;
    float corner=seams+(stroke-.5)*.05;
    float slab_h=smoothstep(.012,.085,corner)*.05+smoothstep(.05,.3,corner)*.018;
    float h=masonry*slab_h-split_stone*.03+stroke*.007+fine*.004*near;
    vec3 n=prelief(vec3(0.,1.,0.),dFdx(world),dFdy(world),h,1.55);

    // Sun-bleached centre, cooler and darker towards the pit's edge.
    float shade = smoothstep(.12,1.05,radial+.25*(broad-.5));
    vec3 warm=mix(vec3(.60,.465,.315),vec3(.49,.385,.29),smoothstep(.35,.65,wash));
    vec3 cool=mix(vec3(.37,.34,.36),vec3(.29,.30,.35),smoothstep(.35,.65,broad));
    vec3 c=mix(warm,cool,shade*.85);
    c*=1.+masonry*seed*.42;
    c=mix(c,c*vec3(1.12,.98,.84),masonry*step(.2,seed)*.7);
    c*=mix(1.,mix(.80,1.17,smoothstep(.2,.8,stroke)),mix(.45,.85,masonry))*mix(.93,1.07,fine);
    float grout=(1.-smoothstep(.006,.045,corner))*masonry;
    c=mix(c,vec3(.115,.085,.09),grout*.86);
    c=mix(c,c*.45,split_stone*.8);
    // Sand gathers in the joints; moss in the cold ones.
    float drift=smoothstep(.55,.75,wash)*(1.-smoothstep(.02,.2,corner));
    c=mix(c,vec3(.55,.43,.29),drift*.45*(1.-shade));
    c=mix(c,vec3(.20,.25,.17),smoothstep(.52,.72,pcloud(p*.4+31.))*masonry*shade*.5*(1.-smoothstep(.05,.3,corner)*.6));

    // Blood: old rust in the stone, darker and glossier where it pooled.
    float cracked=(wash-.5)*1.1+(stroke-.5)*.5+(broad-.5)*.4;
    float blood = stain(p-vec2(6.6,-.94),vec2(-1.15,-1.14),cracked);
    blood += stain(p-vec2(-5.9,.81),vec2(1.96,-.83),cracked);
    blood += stain(p-vec2(.73,5.44),vec2(-.89,.37),cracked);
    blood += stain(p-vec2(-1.01,-6.4),vec2(-.19,1.51),cracked);
    blood += stain(p-vec2(-7.9,-3.6),vec2(1.05,.24),cracked);
    blood += stain(p-vec2(4.09,2.49),vec2(.53,1.39),cracked);
    blood += stain(p-vec2(-3.8,3.61),vec2(-.33,-.61),cracked);
    blood=clamp(blood,0.,1.);
    // The eye is carved, then painted: its grooves catch light on one side.
    float ink=mark(p+.05*(vec2(pnoise(p*3.),pnoise(p*3.+5.))-.5),cracked*.6+.1);
    n=prelief(n,dFdx(world),dFdy(world),-ink*.03,1.2);
    vec3 dye=mix(vec3(.46,.055,.035),vec3(.62,.13,.05),stroke);
    c=mix(c,dye*mix(1.,.55,shade),clamp(ink*(.62+.5*stroke),0.,1.)*.88);
    c=mix(c,vec3(.24,.026,.022)*(.75+.6*stroke),blood*.8);

    // Light: high cold skylight, a warm pool in the middle, firelight from the ring.
    float key=max(dot(n,normalize(vec3(-.39,.81,.55))),0.);
    float flat_key=.81/length(vec3(.39,.81,.55));
    vec3 light=vec3(.36,.35,.46)+vec3(.86,.78,.64)*smoothstep(-.1,1.,key/flat_key*.82)*mix(1.02,.66,shade);
    vec2 out_dir=normalize(oval+.0001);
    float fire=smoothstep(.55,1.,radial)*(.72+.28*cos(bearing*9.))*(.93+.05*sin(TIME*6.+bearing*4.));
    light+=vec3(.62,.25,.07)*fire*(.45+max(dot(n.xz,out_dir),0.)*2.2);
    float slant=p.x-.31*p.y;
    float shaft=exp(-.18*pow(abs(slant+4.),2.))+exp(-.46*pow(abs(slant-4.2),2.));
    light+=vec3(.10,.15,.24)*shaft*(.5+.5*smoothstep(.25,.8,abs(cos(slant*2.7+.3*wash))));
    c*=light;
    vec3 hv=normalize(eye+normalize(vec3(-.39,.81,.55)));
    c+=pow(max(dot(n,hv),0.),40.)*(.06+.5*blood*smoothstep(.4,.7,wash))*vec3(1.,.9,.8);
    // Chipped bright lip, then darkness over the edge.
    c+=vec3(.20,.17,.14)*exp(-max(0.,ragged)*16.)*(.5+stroke);
    c=pshoulder(c);
    if (!OUTPUT_IS_SRGB) c = pow(max(c,vec3(.0)),vec3(2.2));
    ALBEDO = c;
}
