#include "res://HeroArt/Paint.gdshaderinc"
// Painted stone, wood, iron and cloth of the cellar and the prison; `kind` as in Cellar.cs.
void cellar_paint(float kind,vec2 u,vec3 p,float shift,bool joints,inout vec3 col,inout float glimmer,out float h,out vec3 fine,out vec3 rock){
    // The same brush as the arena: washes, dabs that follow the material, dirt and worn edges.
    vec2 seat=u+vec2(floor(p.y*2.9)*.37,shift);
    float wash=pcloud(seat*1.35),soot=pnoise(seat*.62+9.),tarnish=pnoise(seat*.33+21.)-.5;
    float near=1.-smoothstep(.003,.012,length(fwidth(u)));
    vec2 along=kind==1.?u.yx*vec2(3.,1.3):u*3.4;
    float stroke=mix(.52,pstroke(along*.8),.55),fine_n=pnoise(u*46.);
    fine=vec3(fine_n,pnoise(u*46.+7.),fine_n)-.5;
    rock=vec3(wash,pnoise(seat*3.1+4.),pnoise(seat*3.1+15.))-.5;
    h=0.;
    col*=mix(vec3(.86,.84,.92),vec3(1.10,1.06,1.),smoothstep(.25,.75,wash));
    if(kind==0. || kind==7.){
        vec2 line=abs(fract(u*vec2(1.38,3.02)+vec2(step(.5,fract(u.y*1.51))*.5,0.)+.02*rock.gb)-.5);
        float seam=smoothstep(.44,.49,max(line.x,line.y));
        if(joints){ col*=1.-.5*seam; h-=seam*.03; }
        float crack=(1.-smoothstep(0.,.03,pcrack(seat*1.25+wash*.4)))*smoothstep(.5,.7,pnoise(seat*.7+3.))*(1.-smoothstep(.45,.65,min(col.r,col.g)));
        col*=mix(.78,1.2,stroke)*(1.-.5*crack)*mix(.88,1.12,smoothstep(.2,.75,soot));
        col=mix(col,col*vec3(.62,.70,.52),smoothstep(.55,.8,pnoise(seat*.9+31.))*.5*smoothstep(1.6,.1,p.y));
        h+=stroke*.012+fine.x*.004*near-crack*.03;
    }
    if(kind==7.){
        float pools=smoothstep(.02,.26,tarnish+.35*(soot-.5)+.2*rock.y);
        glimmer=.05+pools*.68;
        col*=1.-.4*pools;
        h*=1.-.75*pools;
    }
    if(kind==1.){
        float rings=pnoise(vec2(along.x*1.2+wash*2.,along.y*9.));
        col*=mix(.66,1.22,stroke*.6+rings*.4)*mix(.92,1.1,soot);
        h+=(stroke*.6+rings*.4)*.010;
        glimmer=.09;
    }
    if(kind==2. || kind==8.){
        float rust=smoothstep(.5,.72,wash*.6+soot*.3+stroke*.18);
        col=mix(col*mix(.8,1.25,stroke),vec3(.40,.165,.075)*mix(.7,1.25,stroke),rust*.5);
        h+=stroke*.004+rust*.006*fine.x;
        glimmer=mix(.42,.10,rust);
    }
    if(kind==3.){ float weave=pnoise(u*vec2(120.,70.)); col*=mix(.82,1.14,stroke)*mix(1.,mix(.9,1.08,weave),near); h+=weave*.002*near; }
}
void cellar_streaks(float kind,vec2 u,inout vec3 col){
    // Vertical rust streaks creep down walls below the bars.
    if(kind<3.){
        float streak=pnoise(vec2(u.x*7.,u.y*.5))*.65+pnoise(vec2(u.x*19.,u.y*.8+4.))*.35;
        col=mix(col,col*vec3(.40,.34,.33),smoothstep(.55,.9,streak)*.34);
    }
}
