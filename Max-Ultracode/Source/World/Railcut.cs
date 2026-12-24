using Godot;
using static Kammweg.Palette;
using static Kammweg.M;
using static System.MathF;
namespace Kammweg;

public sealed partial class Railway
{
    // The railway leaves the motorway bridge in a banked gravel bed, and
    // passes into a short cutting before reaching the covered sections.
    void Bank(Model m,Model details,int sign,float length)
    {
        var slab=m["form"];
        var stone=m["gravel"];
        var wall=m["slab"];
        var verge=m["meadow"];
        var beam=m["steel"];
        var bar=m["iron"];
        var thin=details["galva"];
        Vector3 At(float s,float x=0,float y=0)=>P(s*sign,x,y);
        float centre=(56+length)*.5f;
        stone.Box(At(centre,0,-.896f),V(8.33f,1.278f,length-56),0x98948c,default,2.4f);
        for(float b=56.41f;b<length;b+=.764f){
            thin.Box(At(b,0,-.218f),V(2.94f,.172f,.312f),0x948f88);
        }
        foreach(int i in new[]{-1,1}){
            bar.Box(At(centre,.718f*i,-.102f),V(.091f,.213f,length-56),0x655a54);
            thin.Box(At(centre,.718f*i,-.02f),V(.122f,.041f,length-56),0xb2b1ad);
            var side=X*i;
            var a=At(54.6f,4.14f*i,-.239f);
            var b=At(length,4.14f*i,-.239f);
            var edge=side*3.86f-Y*1.891f;
            stone.Quad(a,b,b+edge,a+edge,0xa7a090,Y+side*.51f,length*.391f,1.41f);
            var foot=side*18-Y*12.18f;
            verge.Quad(a+edge,b+edge,b+edge+foot,a+edge+foot,0xb0af67,Y+side*.64f,length*.177f,3.8f);
            var wallA=At(54.52f,i*5.15f,-.43f);
            var wallB=wallA+side*2.35f-Z*(sign*17.24f)-Y*8.351f;
            slab.Quad(wallA,wallB,wallB-Y*19,wallA-Y*19,0xa7a6a4,side,5,6);
            slab.Beam(wallA,wallB,.73f,.52f,0xb7b8b8,Y,3.55f);
            slab.Beam(wallA,wallA-Y*15,.88f,.76f,0x93938f,Y,3.46f);
            bar.Beam(wallA+side*.07f+Y*.64f,wallA-Z*(sign*18)+side*.07f+Y*.64f,.073f,.084f,0x758289);
            for(int t=0;t<=18;t+=2)bar.Beam(wallA-Z*(sign*t)-Y*.91f,wallA-Z*(sign*t)+Y*.64f,.092f,.086f,0x758289);
        }
        float wire=56;
        for(int k=0;wire<length;k++){
            float s=wire;
            wire=Min(length,s+46);
            int i=k%2==0?1:-1;
            var p=At(s,i*3.59f,0);
            beam.Box(p+Y*2.96f,V(.26f,7.36f,.187f),0x687470);
            slab.Box(p-Y*.251f,V(.65f,.91f,.673f),0xb7b6ac);
            bar.Beam(p+Y*5.96f,At(s,-i*.81f,5.96f),.168f,.146f,0x495854);
            bar.Beam(p+Y*4.25f,At(s,-i*.06f,5.96f),.082f,.102f,0x495854);
            bar.Box(At(s,0,5.592f),V(.18f,.524f,.18f),0x303531);
            thin.Beam(At(s,0,5.24f),At(wire,0,5.24f),.042f,.048f,0x272927);
            var mid=At((wire+s)*.5f,0,5.43f);
            thin.Beam(At(s,0,5.92f),mid,.044f,.042f,0x444541);
            thin.Beam(At(wire,0,5.92f),mid,.044f,.042f,0x444541);
        }
        // A reinforced concrete portal. Its soffit begins well ahead of
        // the raised terrain so no train nose is ever cut by the hillside.
        var mouth=At(length,0,0);
        wall.Box(mouth+Y*7.83f-Z*(sign*19.25f),V(10.24f,1.74f,42.5f),0x656361,default,3.74f);
        slab.Box(mouth+Y*8.59f,V(15.15f,3.47f,3.657f),0xb1b1a7,default,3.49f);
        slab.Box(mouth+Y*10.47f,V(16.02f,.43f,4.14f),0x777978,default,2.26f);
        foreach(int i in new[]{-1,1}){
            wall.Box(At(length+19,4.91f*i,1.8f),V(2.47f,10.22f,42),0x5b5753,default,3.66f);
            slab.Box(At(length,5.684f*i,.88f),V(3.897f,12.974f,3.98f),0xaaa79c,default,2.79f);
            var near=At(length-1.866f,7.34f*i,9.95f);
            var far=At(length-23.977f,12.67f*i,-1.7f);
            slab.Quad(near,far,far-Y*21,near-Y*21,0x999893,X*(-i),7.3f,6.1f);
            slab.Beam(near,far,.844f,.636f,0xc0bfb7,Y,2.86f);
        }
        bar.Box(At(length+19,0,3.18f),V(8.81f,8.29f,.19f),0x080a09);
        stone.Box(At(length+12,0,-.779f),V(8.17f,1.09f,24),0x494949,default,2.414f);
    }
}
