shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;

uniform vec3 reaction;
varying vec3 world;
varying vec3 local_point;

void vertex() {
    local_point=VERTEX;
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}

float wear(vec3 p) {
    p=fract(floor(p)*vec3(.1031,.1030,.0973));
    p+=dot(p,p.yzx+33.33);
    return fract((p.x+p.y)*p.z)-.5;
}

void fragment() {
    // Both triangle windings use the same flat, viewer-facing facet normal.
    vec3 n=normalize(cross(dFdx(world),dFdy(world)));
    vec3 eye=normalize(CAMERA_POSITION_WORLD-world);
    if (dot(n,eye)<0.) n=-n;
    vec3 key=normalize(vec3(-.39,.81,.47));
    vec3 furnace=normalize(vec3(.84,.32,-.42));
    float rim=1.-dot(n,eye);
    float bounce=max(dot(n,furnace),0.);
    vec3 base=COLOR.rgb;
    float diffuse=max(.0,dot(key,n));
    float shine=pow(max(.0,dot(n,normalize(eye+key))),22.);
    float edge=pow(max(.0,dot(n,normalize(eye+furnace))),18.);
    float metal=max(UV.y,0.);
    float clean=step(UV.y,0.);
    vec3 cool=vec3(.83,.9,1.);
    vec3 fire=vec3(1.,.51,.19);
    float fleck=wear(local_point*126.);
    float rough=wear(local_point*32.);
    float tint=1.+(.34*fleck+.31*rough)*(1.-.85*clean);
    float exposure=.57+.36*smoothstep(0.,1.32,world.y);
    vec3 c=base*(vec3(.31,.29,.32)+diffuse*vec3(1.0,.99,.93)+.51*fire*bounce);
    c*=mix(vec3(1.),vec3(.69,.34,.28),.62*(1.-clean)*smoothstep(.45,.87,rough+fleck));
    c+=cool*(.07+.50*metal)*shine + fire*(.1+.36*metal)*edge;
    c+=rim*rim*(cool*.21+fire*bounce*.59);
    c*=tint*exposure;
    c=mix(c,base*1.17,UV.x);
    c+=reaction.y*(vec3(.13,.115,.067)+rim*vec3(.48,.42,.23));
    c+=reaction.z*vec3(1.,.22,.016)*(.11+.71*rim*rim);
    c=mix(c,vec3(1.35,.64,.43)+c*.28,reaction.x);
    if (!OUTPUT_IS_SRGB) c=pow(max(c,vec3(0.)),vec3(2.2));
    ALBEDO=c;
}
