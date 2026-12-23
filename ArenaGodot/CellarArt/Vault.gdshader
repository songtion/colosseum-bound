shader_type spatial;
render_mode unshaded,cull_disabled,fog_disabled;
#include "res://CellarArt/Surface.gdshaderinc"
uniform sampler2D grain:repeat_enable,filter_linear;
uniform float gate=0.;
varying vec3 p;
varying vec3 n;
void vertex(){
  if(UV.x==8.)VERTEX.y+=3.81*gate;
  if(UV.x==3. || abs(VERTEX.x)<.37 && VERTEX.y>1.72 && abs(VERTEX.z+4.08)<.3){
    VERTEX.y+=.022*sin(TIME*1.85)*smoothstep(1.15,1.9,VERTEX.y);
  }
  if(UV.x==5.){
    VERTEX.x+=.008*sin(10.*TIME+VERTEX.z*6.);
    VERTEX.y+=.009*sin(19.*TIME+VERTEX.x);
  }
  p=VERTEX;
  n=NORMAL;
}
vec3 direct(vec3 delta,vec3 normal,vec3 eye,vec3 ink,float gloss){
  vec3 ray=normalize(delta);
  float diff=max(.0,dot(ray,normal));
  float spec=pow(max(dot(normal,normalize(ray+eye)),0.),47.);
  return (ink*(.14+.86*diff)+spec*gloss*.22)/(1.+dot(delta,delta)*1.4);
}
float boxdist(vec2 q,vec2 size){
 vec2 d=abs(q)-size;
 return length(max(d,vec2(0.)))+min(max(d.x,d.y),0.);
}
void fragment(){
    vec3 view=normalize(CAMERA_POSITION_WORLD-p);
    vec3 norm=dot(n,view)<0.?-n:n;
    vec3 a=abs(norm);
    vec2 u=(a.y>max(a.x,a.z))?p.xz:(a.x>a.z?p.zy:p.xy);
    float kind=round(UV.x);
    float glimmer=.035;
    vec3 col=COLOR.rgb;
    vec3 fine,rock; float h;
    cellar_paint(kind,u,p,a.x>a.z?7.:0.,abs(p.x)>5.92 && kind==0. && a.x>.8,col,glimmer,h,fine,rock);
    if(kind==8. && p.y>2.31+sqrt(max(0.,1.92-(p.z+.8)*(p.z+.8))))discard;
    if(kind<4. || kind>6.) norm=prelief(norm,dFdx(p),dFdy(p),h,.8*(1.-smoothstep(.003,.012,length(fwidth(p)))));
    float flick=.98+.07*sin(TIME*14.1+p.z)+.045*sin(TIME*8.73);
    if(p.y>.05 && max(abs(p.x),abs(p.z))>5.5) cellar_streaks(kind,u,col);
    vec3 light=mix(vec3(.215,.205,.235),vec3(.27,.29,.35),norm.y*.5+.5)*col*1.2;
    float spot=smoothstep(.54,.96,normalize(p-vec3(0.,3.15,-3.4)).y*-1.);
    light+=direct(vec3(0.,2.96,-3.38)-p,norm,view,col,glimmer)*vec3(1.,.66,.341)*3.3*spot;
    light+=direct(vec3(.5,3.,3.4)-p,norm,view,col,glimmer)*vec3(.61,.755,.82)*2.9;
    vec3 both=vec3(abs(p.x),p.yz);
    vec3 eye=vec3(view.x*sign(p.x),view.yz);
    vec3 neutral=vec3(norm.x*sign(p.x),norm.yz);
    light+=direct(vec3(1.54,1.58,-3.5)-both,neutral,eye,col,glimmer)*vec3(1.,.42,.117)*2.28*flick;
    light+=direct(vec3(1.97,.45,-3.08)-both,neutral,eye,col,glimmer)*vec3(1.,.349,.098)*1.83*flick;
    light+=direct(vec3(0.,2.2,-5.1)-p,norm,view,col,glimmer)*vec3(1.,.088,.023)*2.7;
    light+=direct(vec3(-3.99,2.2,-.81)-p,norm,view,col,glimmer)*vec3(1.,.255,.146)*3.05;
    light+=direct(vec3(5.76,1.8,-.8)-p,norm,view,col,glimmer)*vec3(1.,.364,.095)*2.13*flick;
    light+=direct(vec3(7.26,2.32,-.8)-p,norm,view,col,glimmer)*vec3(1.,.456,.121)*3.54*flick;
    if(p.y<.06){
        float d=min(boxdist(p.xz-vec2(.0,-3.87),vec2(1.89,.67)),boxdist(p.xz-vec2(-5.29,-.8),vec2(.8,1.15)));
        if(kind==7.){
            vec3 pools=vec3(1.,.25,.046)*exp(-2.85*abs(abs(p.x+rock.y*.25)-1.83)-.66*abs(p.z+3.07))*flick;
            pools+=vec3(1.,.29,.071)*exp(-2.1*abs(p.z+1.2+rock.y*.26)-.44*abs(p.x-5.44))*flick;
            pools+=vec3(.96,.102,.027)*exp(-1.27*abs(p.z+.95+rock.x*.4)-.63*abs(p.x+4.38));
            pools+=vec3(.26,.37,.48)*exp(-1.68*abs(p.x+.32+rock.x*.34)-.44*abs(p.z-2.84));
            light+=pools*glimmer*(.34+rock.z*.48+fine.y*.21);
        }
        light*=.13+.87*smoothstep(-.22,.6,d);
        light*=.43+.57*smoothstep(-.16,.51,6.-max(abs(p.x),abs(p.z)));
    }
    if(p.y>1.08 && p.y<1.1 && p.z< -3.194 && p.z> -4.49){
        float hands=boxdist(both.xz-vec2(.644,-3.467),vec2(.15,.17));
        float ledger=boxdist(p.xz-vec2(0.,-3.756),vec2(.4,.318));
        float books=boxdist(both.xz-vec2(1.496,-4.113),vec2(.24,.18));
        light*=.21+.79*smoothstep(-.06,.068,min(books,min(hands,ledger)));
    }
    if(p.z< -4.4 && p.y<1.12 && abs(p.x)<1.76)light*=.18;
    if(kind==4.)light=col;
    if(kind==5.)light=col*flick;
    if(kind==6.)light=col*(.84+fine.g*.05);
    if(p.x>6.1){
        float h=smoothstep(6.,10.91,p.x);
        float glow=exp(-length(p.yz-vec2(2.94,-.8))*1.49);
        light=mix(light,vec3(1.,.355,.082)+vec3(.06,.38,.19)*glow,h);
    }
    if(kind<4. || kind>6.){
        // Candle-coloured outline on worn metal and wood, as on the figures.
        float edge=pow(1.-max(dot(norm,view),0.),3.);
        light+=.4*edge*col*vec3(.55,.34,.22)*(.25+glimmer);
        light=pvivid(light*1.12,1.08); light=pshoulder(mix(light,pclear(light),.6));
    }
    light+=vec3(.011,.009,.017);
    if(!OUTPUT_IS_SRGB)light=pow(max(light,vec3(0.)),vec3(2.2));
    ALBEDO=light;
}
