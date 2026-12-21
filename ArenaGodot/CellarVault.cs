using Godot;
using System;
using static System.MathF;
using V=Godot.Vector3;

public partial class Cellar
{
    public const float VaultX=-1.58f;
    MeshInstance3D vaultFrame,vaultDoor;
    public void MountVault(int best,Run.DeathMask[] masks,int chosen)
    {
        foreach(var old in new[]{vaultFrame,vaultDoor})
            if(old!=null){old.Visible=false;old.QueueFree();}
        Frame(VaultX,5.26f,PI);
        const uint coal=0x1b161b, copper=0x985634, gilt=0xe9bb6e;
        Box(0,1.54f,0,3.48f,3.1f,.36f,coal);
        Box(0,1.29f,.197f,2.05f,2.31f,.03f,0x271416,Ink);
        Ring(P(0,1.49f,.218f),.855f,.024f,gilt,Shine,48);
        Ring(P(0,1.49f,.222f),.798f,.009f,copper,Shine,48);
        for(int i=0;i<56;i++)
        {
            var d=Polar(i*Tau/56);
            Rod(P(0,1.49f,.22f)+d*.73f,P(0,1.49f,.22f)+d*(i%4==0?.62f:.69f),.008f,gilt,Shine,5);
        }
        // The original ledger is fastened to the far wall behind the rising door.
        Box(0,1.5f,.224f,1.21f,.83f,.018f,0x792c1e,Shine);
        foreach(int s in new[]{-1,1})
        {
            Box(s*.284f,1.5f,.24f,.539f,.75f,.016f,s>0?0xe8ba79u:0xc19b67u,Shine);
            for(int i=0;i<13;i++)
            {
                float w=i%4==0?.286f:.416f;
                Box(s*.284f,1.793f-i*.048f,.252f,w,.012f,.005f,0x653d2b,Ink);
            }
            for(int i=0;i<3;i++)Box(s*.266f,1.55f-i*.141f,.257f,.434f,.022f,.004f,0x991916,Ink);
        }
        Rod(P(.285f,1.262f,.254f),P(.285f,1.262f,.282f),.136f,0xa10e0a,Shine,12);
        Ring(P(.285f,1.262f,.285f),.095f,.014f,gilt,Shine,8);
        for(int k=0;k<8;k++)
            Box(0,.15f+k*.122f,.22f,1.98f-k*.146f,.12f,.018f,(uint)(0x4e2b22+0x110e08*k),Shine);
        Box(0,.093f,.34f,3.62f,.185f,.67f,Steel);
        Box(0,2.53f,.28f,3.54f,.15f,.38f,copper);
        Box(0,3.34f,.25f,3.56f,.18f,.46f,Steel);
        Box(0,3.22f,.28f,3.47f,.045f,.37f,Brass);
        foreach(int s in new[]{-1,1})
        {
            float x=s*1.46f;
            Box(x,1.36f,.24f,.48f,2.4f,.21f,0x3a2929);
            for(int k=0;k<3;k++)Box(x+(k-1)*.174f,1.36f,.36f,.034f,2.32f,.046f,copper);
            for(int k=0;k<10;k++)
                Rod(P(x+.21f*s,.25f+.235f*k,.35f),P(x+.21f*s,.25f+.235f*k,.405f),.04f,Brass,Iron,6);
            for(int k=0;k<2;k++)
            {
                int index=k*2+(s==1?1:0);
                bool unlocked=best>=index+5;
                float y=1.94f-k*1.05f;
                V center=P(x,y,.47f);
                Ring(center-Z*.01f,.265f,.245f,coal,Iron,8);
                Ring(center,.26f,.026f,unlocked?gilt:Steel,unlocked?Shine:Iron,8);
                var a=center+P(-.096f,.018f,.04f);
                var b=a+X*.192f;
                Rod(a,a+Y*.133f,.023f,gilt);
                Rod(a+Y*.133f,b+Y*(unlocked?.206f:.133f),.023f,gilt);
                Rod(b+Y*(unlocked?.206f:.133f),b+Y*(unlocked?.148f:0),.023f,gilt);
                Box(x,y-.057f,.535f,.265f,.19f,.076f,unlocked?Brass:Rust);
                Rod(center+P(0,-.038f,.109f),center+P(0,-.038f,.127f),.046f,unlocked?0x92f7d0u:0x250e0eu,Shine);
                Box(x,y-.086f,.59f,.036f,.073f,.02f,coal);
            }
            Candle(x,.19f,.59f,.19f,.05f);
        }
        // Three separate castings on the iron lintel. An empty bracket has no face.
        for(int i=0;i<3;i++)
        {
            float x=(i-1)*1.02f;
            var p=P(x,2.92f,.31f);
            Rod(p-Z*.14f,p,.361f,coal,Iron,12);
            Ring(p+Z*.016f,.358f,.023f,i==chosen?0xffd47bu:Brass,i==chosen?Shine:Iron,12);
            if(masks[i]!=null)Effigy(p,masks[i].Face,i==chosen);
            else
            {
                Rod(p+Y*.1f,p+Z*.12f,.032f,Brass);
                Rod(p+Z*.12f,p+Z*.124f+Y*.084f,.025f,Steel);
            }
        }
        vaultFrame=Commit("Vault • mask gallery",shader);
        Box(0,1.31f,.3f,2.45f,2.32f,.135f,coal);
        for(int i=-5;i<=5;i++)Box(i*.208f,1.31f,.373f,.20f,2.17f,.032f,0x493735,Wood);
        foreach(int s in new[]{-1,1})
        {
            Box(s*1.125f,1.31f,.427f,.115f,2.27f,.084f,Brass);
            Box(0,1.31f+s*1.062f,.425f,2.2f,.085f,.09f,copper);
            for(int k=-1;k<=1;k++)Box(.97f*s,1.31f+.81f*k,.47f,.42f,.125f,.12f,Steel);
        }
        V c=P(0,1.31f,.51f);
        Rod(c-Z*.11f,c,.99f,0x292326,Iron,32);
        Ring(c+Z*.008f,.99f,.054f,Brass);
        Ring(c+Z*.012f,.82f,.018f,copper);
        Ring(c+Z*.019f,.63f,.052f,Brass);
        for(int i=0;i<40;i++)
        {
            var d=Polar(i*Tau/40);
            Rod(c+.92f*d,c+.92f*d+Z*.063f,.032f,Steel,Iron,6);
            Rod(c+.79f*d+Z*.022f,c+(i%5==0?.643f:.714f)*d+Z*.022f,.012f,gilt);
        }
        Ring(c+Z*.11f,.51f,.052f,gilt);
        for(int i=0;i<8;i++)
        {
            var d=Polar(i*Tau/8);
            Rod(c+Z*.1f,c+Z*.1f+.49f*d,.032f,Brass);
            Rod(c+Z*.1f+.49f*d,c+Z*.19f+.49f*d,.045f,copper);
        }
        Rod(c,c+Z*.19f,.235f,copper,Iron,8);
        Ring(c+Z*.2f,.196f,.033f,best==8?gilt:Steel,best==8?Shine:Iron,8);
        Rod(c+Z*.2f,c+Z*.218f,.107f,best==8?0xffd156u:0xd82717u,Flame,4);
        vaultDoor=Commit("Vault • sealed gate",shader);
        Frame();
    }
    public void Unseal(float t)
    {
        if(vaultDoor!=null)vaultDoor.Position=Y*(2.39f*t);
    }
    void Effigy(V p,Fighter.Mould face,bool selected)
    {
        uint metal=face.Tier==0?0xffcc6au:face.Kind%3==0?0xc78261u:face.Kind%3==1?0xabb2b7u:0xd6b58cu;
        V At(float x,float y,float z)=>p+P(x,y,z);
        float w=.185f+.014f*(face.Kind%4);
        foreach(int s in new[]{-1,1})
        {
            float x=w*s;
            V top=At(0,.277f,.1f),brow=At(0,.058f,.232f),jaw=At(0,-.253f,.169f);
            V temple=At(x,.07f,.1f),cheek=At(x*.82f,-.102f,.14f);
            Face(top,At(x*.78f,.205f,.08f),temple,brow,metal);
            Face(temple,cheek,At(x*.28f,-.064f,.217f),brow,Black);
            Face(brow,At(x*.28f,-.064f,.217f),At(0,-.104f,.297f),At(0,-.104f,.297f),metal);
            Face(cheek,At(x*.56f,-.208f,.109f),jaw,At(x*.28f,-.064f,.217f),metal);
            Face(jaw,At(0,-.093f,.222f),At(x*.28f,-.064f,.217f),At(x*.28f,-.064f,.217f),Steel);
            Rod(At(x*.19f,.047f,.229f),At(x,.114f,.102f),.032f,Brass,Iron,5,.014f);
            Rod(At(x*.24f,.002f,.211f),At(x*.81f,.047f,.151f),.018f,selected?0xffcd52u:0xd23521u,Flame,5,.009f);
            if(face.Kind==7)
            {
                Rod(At(x*.47f,.145f,.175f),At(s*.19f,.337f,.118f),.064f,metal,Iron,5,.003f);
                Rod(At(x*.87f,.118f,.139f),At(s*.334f,.244f,.224f),.056f,Brass,Iron,5,.002f);
                Rod(At(s*.11f,-.096f,.205f),At(s*.052f,-.278f,.245f),.04f,Brass,Iron,4,.001f);
                Ring(At(x,-.087f,.161f),.066f,.014f,Brass,Shine,9);
            }
            else if(face.Species.Contains("고블린"))
            {
                Rod(At(0,-.024f,.254f),At(0,-.15f,.372f),.067f,metal,Iron,5,.008f);
                Rod(temple,At(.349f*s,.19f,.121f),.08f,metal,Iron,5,.001f);
                Ring(At(x,-.031f,.171f),.044f,.013f,0xe9bb6e,Shine,10);
                Rod(At(s*.103f,-.174f,.225f),At(s*.087f,-.1f,.263f),.021f,Bone,Stone,5,.001f);
            }
            else if(face.Species.Contains("오크") || face.Kind==6)
                Rod(At(x*.48f,-.178f,.202f),At(x*.59f,-.056f,.269f),.036f,Bone,Stone,6,.002f);
            else if(face.Species.Contains("엘프") || face.Kind==2)
            {
                for(int k=0;k<3;k++)
                    Rod(temple-Y*.054f*k,At((.37f-.028f*k)*s,.216f-.083f*k,.108f),.048f,Brass,Iron,5,.002f);
                Rod(At(.018f*s,.118f,.201f),At(.052f*s,.334f,.118f),.064f,metal,Iron,5,.003f);
            }
            else
                Rod(At(x*.74f,.155f,.1f),At(s*.249f,.31f,.169f),.061f,Rust,Iron,5,.002f);
            for(int j=1;j<=3;j++)Rod(At(s*.024f*j,-.125f,.227f),At(s*.021f*j,-.208f,.189f),.008f,Black);
        }
        Rod(At(0,.155f,.16f),At(0,.155f,.207f),.04f,selected?0xfde78bu:0xa02821u,Shine,4);
    }
}
