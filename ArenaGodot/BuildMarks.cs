using Godot;
using System;
using V=Godot.Vector2;

public partial class Game
{
    static Color BuildTint(int id)=>Run.Family(id) switch
    {
        0=>new("ff8973"),1=>new("8dd8a6"),2=>new("86bdf4"),3=>new("d9a5ef"),
        4=>new("eda964"),5=>new("ced1ba"),_=>new("edcb83")
    };

    // Etched seals. The input and output runes on a converter can be read
    // even when the machine renders the card at half resolution.
    void DrawBuildMark(int id,Rect2 frame,Color trim)
    {
        var tint=BuildTint(id);
        var m=frame.GetCenter();
        float scale=Math.Min(frame.Size.X,frame.Size.Y)/100;
        pen.DrawRect(frame,Ink);
        pen.DrawRect(frame.Grow(-3),tint.Darkened(.86f));
        void Line(V a,V b,Color c,float width=2)=>pen.DrawLine(m+a*scale,m+b*scale,c,Math.Max(1,width*scale),true);
        var muted=tint.Darkened(.5f);
        for(int j=0;j<24;j++)
        {
            V dir=V.Right.Rotated(Mathf.Tau*j/24);
            Line(dir*39,dir*(j%3==0?45:41),muted,1);
        }
        pen.DrawArc(m,37*scale,0,Mathf.Tau,48,muted,1.5f*scale,true);
        pen.DrawRect(frame,trim,false,2);
        void Rune(string action,float shift,float factor)
        {
            V P(float x,float y)=>new V(shift+x*factor,y*factor);
            void Stroke(params V[] points)
            {
                for(int j=1;j<points.Length;j++)Line(points[j-1],points[j],tint,2.8f*factor);
            }
            switch(action)
            {
                case "패링":
                    Stroke(P(0,-15),P(12,-10),P(10,6),P(0,16),P(-10,6),P(-12,-10),P(0,-15));
                    Stroke(P(0,-12),P(0,12));break;
                case "회피":
                    for(int j=-1;j<=1;j++)Stroke(P(-7,j*8-5),P(6,j*8),P(-7,j*8+5));break;
                case "피격":
                    Stroke(P(0,-17),P(10,2),P(9,10),P(0,15),P(-9,10),P(-10,2),P(0,-17));
                    Stroke(P(-5,4),P(-3,8));break;
                case "스킬":
                    Stroke(P(0,-17),P(4,-4),P(13,0),P(4,4),P(0,17),P(-4,4),P(-13,0),P(-4,-4),P(0,-17));break;
                case "치명타":
                    Stroke(P(7,-16),P(-10,2),P(1,2),P(-5,16),P(11,-3),P(1,-3),P(7,-16));break;
                case "상태이상":
                    Stroke(P(-6,-15),P(6,-15),P(6,-5),P(13,9),P(9,14),P(-9,14),P(-13,9),P(-6,-5),P(-6,-15));
                    Stroke(P(-8,5),P(8,5));break;
                default:
                    Stroke(P(-6,5),P(6,-14),P(13,-16),P(12,-9),P(-2,8));
                    Stroke(P(-11,1),P(2,12));Stroke(P(-5,6),P(-12,15));break;
            }
        }
        var input=Run.Traits[id].Detail.Split(' ')[0];
        if(Run.OutputOf(id) is {} output)
        {
            Rune(input,-21,.81f);Rune(output,21,.81f);
            Line(new(-7,0),new(7,0),Yellow);
            Line(new(1,-5),new(7,0),Yellow);Line(new(1,5),new(7,0),Yellow);
        }
        else
        {
            Rune(id==Run.Rampage?"회피":input,0,1.32f);
            string mark=id switch {Run.Rampage or Run.Echo=>"×2",Run.Heart or Run.Archmage=>"×",Run.Pain=>"G",_=>"+"};
            Text(mark,m.X,m.Y+29*scale,(int)Math.Max(9,14*scale),Yellow,0,40*scale);
        }
    }
}
