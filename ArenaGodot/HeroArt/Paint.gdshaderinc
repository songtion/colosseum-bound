// Shared brushwork for scenery.
float phash(vec2 p){ vec3 q=fract(vec3(p.xyx)*.1031); q+=dot(q,q.yzx+33.33); return fract((q.x+q.y)*q.z); }
vec2 phash2(vec2 p){ vec3 q=fract(vec3(p.xyx)*vec3(.1031,.1030,.0973)); q+=dot(q,q.yzx+33.33); return fract((q.xx+q.yz)*q.zy); }
float pnoise(vec2 p){ vec2 i=floor(p),f=fract(p); f=f*f*(3.-2.*f); return mix(mix(phash(i),phash(i+vec2(1,0)),f.x),mix(phash(i+vec2(0,1)),phash(i+vec2(1,1)),f.x),f.y); }
float pcloud(vec2 p){ return pnoise(p)*.5+pnoise(p*2.07+11.)*.27+pnoise(p*4.31+5.)*.15+pnoise(p*8.9+3.)*.08; }
// Long dabs of the brush, crossing in two directions.
float pstroke(vec2 p){ float w=pnoise(p*1.3)*2.; return pnoise(vec2(p.x*6.+w,p.y*1.7+w))*.55+pnoise(vec2(p.x*2.1-p.y*3.1,p.y*7.+p.x))*.45; }
// Distance to the nearest crack of a cell pattern.
float pcrack(vec2 p){
    vec2 i=floor(p),f=fract(p),mg=vec2(0.),mr=vec2(0.); float md=8.;
    for(int y=-1;y<=1;y++) for(int x=-1;x<=1;x++){ vec2 g=vec2(float(x),float(y)),r=g+phash2(i+g)-f; float d=dot(r,r); if(d<md){ md=d; mr=r; mg=g; } }
    md=8.;
    for(int y=-2;y<=2;y++) for(int x=-2;x<=2;x++){ vec2 g=mg+vec2(float(x),float(y)),r=g+phash2(i+g)-f; if(dot(mr-r,mr-r)>.00001) md=min(md,dot(.5*(mr+r),normalize(r-mr))); }
    return md;
}
vec3 prelief(vec3 n,vec3 dx,vec3 dy,float h,float k){
    vec3 r1=cross(dy,n),r2=cross(n,dx); float det=dot(dx,r1);
    return normalize(abs(det)*n-sign(det)*(dFdx(h)*r1+dFdy(h)*r2)*k);
}
// Fuller colour without touching the light: the clean, hand-painted finish.
vec3 pvivid(vec3 c,float k){ return max(mix(vec3(dot(c,vec3(.3,.59,.11))),c,k),vec3(0.)); }
// Clear air: shadows sink and lit planes lift around a middle tone, hue kept, so paint never looks milky.
vec3 pclear(vec3 c){ float g=dot(max(c,vec3(0.)),vec3(.3,.59,.11)),d=.34*pow(g/.34,1.20),l=1.-.66*pow(max(1.-g,0.)/.66,1.24); return c*(mix(d,l,step(.34,g))/max(g,.001)); }
// Bright values roll off well short of white, so nothing in the arena glares.
vec3 pshoulder(vec3 c){ return mix(c,.50+.25*(1.-exp(-(c-.50)/.25)),step(.50,c)); }
