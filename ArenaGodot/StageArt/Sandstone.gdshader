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

// Lines are as soft as the pixel they fall on, so none of them breaks into steps.
float band(float value, float radius, float width, float px) {
    return 1.0 - smoothstep(width-px*.35, width+.014+px*.8, abs(value-radius));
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
float mark(vec2 p, float noise, float px) {
    float r = length(p);
    float a = atan(p.x+.0001,-p.y);
    float ink = band(r,3.29,.08,px)+band(r,3.58,.026,px);
    vec2 z = abs(p);
    ink += band(max(z.x*.54-.03,z.y*.51),.022,.014,px)*step(r,4.);
    ink += band(length(vec2(z.x,.68*z.y+2.23)),3.16,.079,px);
    ink += band(r,.96,.093,px) + band(r,.76,.028,px);
    ink += 1.-smoothstep(.22,.255,z.x+.34*z.y);
    vec2 notches = fold_sector(a,r,36.);
    ink += band(notches.y,0.,.014,px)*band(notches.x,3.39,.11,px);
    vec2 claw = fold_sector(a,r,8.);
    ink += band(claw.y,0.,.038,px)*band(claw.x,3.52,.57,px);
    ink += band(abs(claw.x-3.72)+claw.y*1.27,.38,.029,px);
    ink += band(length(claw-vec2(2.93,0.)),.12,.044,px);
    ink += band(z.x,0.,.056,px)*band(z.y,2.94,.99,px);
    ink += band(z.x,.37,.029,px)*band(z.y,2.66,.46,px);
    ink += band(z.y,0.,.033,px)*band(z.x,2.54,.46,px);
    return min(ink,1.)*clamp(.68+noise,0.,1.);
}

void fragment() {
    vec2 p = floor_pos;
    vec3 world=vec3(p.x,0.,p.y),eye=normalize(CAMERA_POSITION_WORLD-world);
    float wash=pcloud(p*.55),broad=pcloud(p*.17+9.),stroke=mix(.5,pcloud(p*1.9+17.),.75),px=.5*(fwidth(p.x)+fwidth(p.y));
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
    float ragged=rim+.09*(wash-.5);
    float split=bearing*80./TAU+.06*(pnoise(p*3.)-.5);
    float gap=(.5-abs(fract(split)-.5))*TAU*r/80.;
    float slab=hash(vec2(mod(floor(split),80.),8.));
    float outer=1.-smoothstep(.55,.60,ragged);
    seams=mix(seams,min(gap,abs(ragged-.575)),outer);
    seed=mix(seed,slab,outer);
    masonry=max(masonry,outer);

    // Height: pillowed slabs, chipped corners, a few cracked right through.
    float crack=pcrack(p*1.15+seed*7.+wash*.35);
    float split_stone=(1.-smoothstep(.0,.03+px*1.3,crack))*(.04/(.04+px*.5))*step(.12,seed+(broad-.5)*.6)*masonry;
    float corner=seams+(stroke-.5)*.05;
    // The bevel leans straight away from its joint: a true slope, not one guessed from neighbouring pixels.
    float across=fract(q/.87),along=fract(tile);
    vec2 outward=normalize(oval/extent+.0001),side=vec2(-outward.y,outward.x);
    bool ringed=.87*(.5-abs(across-.5))<(.5-abs(along-.5))*TAU*r/max(1.,lanes);
    vec2 lean=ringed?outward*sign(.5-across):side*sign(.5-along);
    float bevel=clamp((corner-.006)/(.085+px),0.,1.);
    vec3 n=normalize(vec3(0.,1.,0.)-vec3(lean.x,0.,lean.y)*bevel*(1.-bevel)*4.*.42*masonry*(1.-outer)*(.09/(.09+px)));

    // Sun-bleached centre, cooler and darker towards the pit's edge.
    float shade = smoothstep(.12,1.05,radial+.25*(broad-.5));
    vec3 warm=mix(vec3(.60,.445,.29),vec3(.55,.40,.26),smoothstep(.35,.65,wash));
    vec3 cool=mix(vec3(.50,.385,.28),vec3(.45,.36,.275),smoothstep(.35,.65,broad));
    vec3 c=mix(warm,cool,shade*.80);
    c*=1.+masonry*seed*.20;
    c=mix(c,c*vec3(1.12,.98,.84),masonry*step(.2,seed)*.3);
    c*=mix(1.,mix(.88,1.09,smoothstep(.3,.7,stroke)),1.);
    float grout=(1.-smoothstep(-px*.3,.030+px*.65,corner))*masonry*(.06/(.06+px*.5));
    c=mix(c,c*vec3(.42,.38,.38),grout*.78);
    c*=1.+.16*masonry*smoothstep(.03+px*.65,.05+px*1.2,corner)*(1.-smoothstep(.05+px*1.2,.13+px*2.,corner))*step(0.,-lean.y-.2*lean.x);
    // Dry earth between the slabs: small painted scallops, as on beaten ground.
    float scale=pcrack(p*2.3+broad*2.); c*=mix(1.,.90,(1.-smoothstep(.02,.13+px,scale))*mix(1.,.45,masonry));
    c=mix(c,c*.46,split_stone*.7);
    // Sand gathers in the joints; moss in the cold ones.
    float drift=smoothstep(.55,.75,wash)*(1.-smoothstep(.02,.2,corner));
    c=mix(c,vec3(.55,.43,.29),drift*.45*(1.-shade));
    c=mix(c,vec3(.20,.25,.17),smoothstep(.52,.72,pcloud(p*.4+31.))*masonry*shade*.10*(1.-smoothstep(.05,.3,corner)*.6));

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
    float ink=mark(p+.05*(vec2(pnoise(p*3.),pnoise(p*3.+5.))-.5),cracked*.35+.12,px);
    vec3 dye=mix(vec3(.46,.055,.035),vec3(.62,.13,.05),stroke);
    c=mix(c,dye*mix(1.,.55,shade),clamp(ink*(.62+.5*stroke),0.,1.)*.46);
    c=mix(c,vec3(.24,.026,.022)*(.75+.6*stroke),blood*.72);

    // Light: high cold skylight, a warm pool in the middle, firelight from the ring.
    float key=max(dot(n,normalize(vec3(-.39,.81,.55))),0.);
    float flat_key=.81/length(vec3(.39,.81,.55));
    vec3 light=vec3(.44,.45,.56)+vec3(.86,.79,.64)*smoothstep(-.1,1.,key/flat_key*.82)*mix(.98,.84,shade);
    vec2 out_dir=normalize(oval+.0001);
    float fire=smoothstep(.55,1.,radial)*(.72+.28*cos(bearing*9.))*(.93+.05*sin(TIME*6.+bearing*4.));
    light+=vec3(.36,.17,.06)*fire*(.45+max(dot(n.xz,out_dir),0.)*2.2);
    float slant=p.x-.31*p.y;
    float shaft=exp(-.18*pow(abs(slant+4.),2.))+exp(-.46*pow(abs(slant-4.2),2.));
    light+=vec3(.10,.15,.24)*shaft*(.5+.5*smoothstep(.25,.8,abs(cos(slant*2.7+.3*wash))));
    c*=light;
    vec3 hv=normalize(eye+normalize(vec3(-.39,.81,.55)));
    c+=pow(max(dot(n,hv),0.),40.)*(.01+.08*blood*smoothstep(.4,.7,wash))*vec3(1.,.9,.8);
    // Chipped bright lip, then darkness over the edge.
    c+=vec3(.10,.085,.07)*exp(-max(0.,ragged)*16.)*(.5+stroke);
    // Matched to Warcraft III ground: a quiet mid-dark earth the fighters stand out from.
    c=pshoulder(pvivid(c*vec3(.71,.715,.70),.98));
    if (!OUTPUT_IS_SRGB) c = pow(max(c,vec3(.0)),vec3(2.2));
    ALBEDO = c;
}
