shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;

// Conjured solids (rock, ice, steel, chains) in the fighters' painted finish.
// UV + UV2.x: position from the middle of the piece, for strokes that travel with it.
varying vec3 spot;
varying vec3 world;
varying vec3 facing_out;
void vertex(){ spot=vec3(UV,UV2.x); world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz; facing_out=NORMAL; }
float hash(vec3 p){ p=fract(p*vec3(.1031,.1030,.0973)); p+=dot(p,p.yzx+33.33); return fract((p.x+p.y)*p.z); }
float noise(vec3 p){ vec3 i=floor(p),f=fract(p); f=f*f*(3.-2.*f); i+=57.;
    return mix(mix(mix(hash(i),hash(i+vec3(1,0,0)),f.x),mix(hash(i+vec3(0,1,0)),hash(i+vec3(1,1,0)),f.x),f.y),mix(mix(hash(i+vec3(0,0,1)),hash(i+vec3(1,0,1)),f.x),mix(hash(i+vec3(0,1,1)),hash(i+vec3(1,1,1)),f.x),f.y),f.z); }
void fragment(){
    vec3 paint=COLOR.rgb,n=normalize(facing_out),eye=normalize(CAMERA_POSITION_WORLD-world);
    float wash=noise(spot*11.),h=noise(spot*34.)*.7+noise(spot*90.)*.3;
    vec3 dx=dFdx(world),dy=dFdy(world),r1=cross(dy,n),r2=cross(n,dx); float det=dot(dx,r1);
    n=normalize(abs(det)*n-sign(det)*(dFdx(h)*r1+dFdy(h)*r2)*.0035);
    float top=max(paint.r,max(paint.g,paint.b)),low=min(paint.r,min(paint.g,paint.b));
    float glow=smoothstep(.8,.97,top)*smoothstep(.1,.45,top-low);
    float smooth_kind=smoothstep(.62,.8,top)*(1.-glow);
    vec3 base=paint*mix(vec3(.88,.87,.94),vec3(1.14,1.12,1.06),smoothstep(.2,.8,wash))*mix(.94,1.06,h);
    float key=dot(n,normalize(vec3(-.4,.8,.45)));
    vec3 c=base*(mix(vec3(.38,.36,.42),vec3(.56,.60,.70),n.y*.5+.5)+smoothstep(-.12,.75,key)*vec3(.76,.71,.62)+max(dot(n,normalize(vec3(.84,.22,-.42))),0.)*vec3(.42,.22,.09));
    float face=max(dot(n,eye),0.),rim=pow(1.-face,2.6);
    c+=smooth_kind*pow(max(dot(n,normalize(eye+normalize(vec3(-.4,.8,.45)))),0.),14.)*.10;
    c+=rim*.4*mix(vec3(.22,.24,.3),paint*.8,max(glow,smooth_kind));
    // Magic burns from inside: hottest where the surface faces the viewer.
    c=mix(c,paint*(.72+.35*h)+vec3(.26,.22,.16)*pow(face,3.)*(.35+.65*h),glow*.85);
    c=mix(c,.52+.27*(1.-exp(-(c-.52)/.27)),step(.52,c));
    if(!OUTPUT_IS_SRGB) c=pow(max(c,vec3(0.)),vec3(2.2));
    ALBEDO=c;
}
