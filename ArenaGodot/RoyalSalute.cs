using Godot;

// The collector's face, ember eyes and sleeves follow the same motion.
// Claws stay planted on the ledger as he pushes himself up and bows.
public partial class Cellar
{
    internal void SaluteFirstSeat(float t)
    {
        if(keeper==null || eyes==null)return;
        float rise=Mathf.SmoothStep(.041f,.64f,t)*(1-Mathf.SmoothStep(2.83f,3.76f,t));
        float bow=Mathf.SmoothStep(.62f,1.14f,t)*(1-Mathf.SmoothStep(2.45f,3.36f,t));
        var pivot=new Vector3(0,1.12f,-4.64f);
        var pose=new Basis(Vector3.Up,.36f*rise)*new Basis(Vector3.Right,.31f*bow-.05f*rise);
        var up=new Vector3(.073f*rise,.339f*rise-.075f*bow,.029f*rise);
        keeper.Transform=eyes.Transform=At(pose,pivot,pivot+up);
        for(int i=0;i<2;i++)
        {
            var shoulder=keeper.Transform*shoulders[i];
            var elbow=elbows[i]+new Vector3((2*i-1)*.11f*rise,.22f*rise,.04f*bow);
            uppers[i].Transform=Limb(shoulders[i],elbows[i],shoulder,elbow);
            lowers[i].Transform=Limb(elbows[i],wrists[i],elbow,wrists[i]);
        }
    }
}
