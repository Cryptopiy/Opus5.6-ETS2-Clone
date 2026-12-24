using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    // The volume and its stitch curves are extracted together in Tools/glove.py.
    static readonly Vector3 Dorsal=V(.48062888f,.34663016f,.8055082f);
    static readonly Vector3 Carpus=V(.016f,-.090f,.068f);
    static readonly Vector3 ArmLine=V(-.10790326f,-.8882037f,.44659957f);
    static Vector3 Handed(Vector3 v,int side)=>V(v.X*side,v.Y,v.Z);
    Model Grip(int side)
    {
        if(!gloves)return BareHand(side);
        Model hand=new();
        using var stream=new System.IO.MemoryStream(Godot.FileAccess.GetFileAsBytes("res://Textures/mitten.dat"));
        using var file=new System.IO.BinaryReader(stream);
        Vector3 Point()=>V(file.ReadSingle()*side,file.ReadSingle(),file.ReadSingle());
        var hide=hand[classic?"antique":"milled"];
        var edge=hand["tpe"];
        var silk=hand["suit"];
        int points=file.ReadInt32(),faces=file.ReadInt32(),guides=file.ReadInt32();
        uint shade=luxury?0x834326u:classic?0xffead5u:0x2a2623u;
        uint piping=luxury?0x542a18u:classic?0x281e18u:0x141210u;
        uint woven=luxury?0xd29358u:classic?0xb3804du:0xaf9e80u;
        for(int k=0;k<points;k++){
            var p=Point()*.001f;var normal=Point();
            hide.Vert(p,normal,new(p.X,p.Y),shade);
        }
        for(int j=0;j<faces;j++){
            int a=file.ReadInt32(),b=file.ReadInt32(),c=file.ReadInt32();
            hide.Tri(a,side<0?c:b,side<0?b:c);
        }
        for(int j=0;j<guides;j++){
            int type=file.ReadInt32(),count=file.ReadInt32();
            Vector3[] curve=new Vector3[count],normals=new Vector3[count];
            for(int i=0;i<count;i++){
                var p=Point()*.001f;var n=Point();
                curve[i]=p;normals[i]=n;
            }
            if(type==2){
                if(classic)continue;
                for(int i=0;i<count;i++){
                    var n=normals[i];
                    var p=curve[i]+n*.00037f;
                    edge.Disk(p,n,.00095f,luxury?0x200f08u:0x090b0du,9);
                    hide.Torus(p,n,.00096f,.00017f,Tint(shade,.87f),9,4);
                }
                continue;
            }
            bool main=type==0;
            float radius=main?.00094f:.00045f;
            float path=0;
            for(int i=1;i<count;i++){
                var p=curve[i-1];var q=curve[i];var n=normals[i-1];var u=normals[i];
                float len=p.DistanceTo(q);
                if(len>.0068f||len<.00014f)continue;
                var tangent=(q-p)/len;
                edge.Rod(p+n*.000076f,q+u*.000076f,radius,piping,6,false);
                if(main){
                    for(int e=-1;e<=1;e+=2){
                        var a=p+n*.00038f+n.Cross(tangent)*(.00199f*e);
                        var b=q+u*.00038f+u.Cross(tangent)*(.00199f*e);
                        float pitch=.00353f;
                        for(int k=(int)(path/pitch);k<=(int)((path+len)/pitch);k++){
                            float lo=Sat(((k+.043f)*pitch-path)/len);
                            float hi=Sat(((k+.704f)*pitch-path)/len);
                            if(hi>lo+.001f)silk.Rod(a.Lerp(b,lo),a.Lerp(b,hi),.00038f,woven,4,false);
                        }
                    }
                }
                path+=len;
            }
        }
        Gauntlet(hand,side,shade,piping,woven);
        Articulation(hand,side);
        return hand;
    }

    void Gauntlet(Model m,int side,uint shade,uint piping,uint woven)
    {
        var hide=m[classic?"antique":"milled"];
        var edge=m["tpe"];
        var silk=m["suit"];
        var right=Handed(Dorsal.Cross(ArmLine),side)*side;
        var top=Handed(Dorsal,side);
        var dir=Handed(ArmLine,side);
        var center=Handed(Carpus,side);
        Vector3 Place(float a,float z,float r=0)=>center+dir*z+
            right*((.0359f+r-.15f*z)*Cos(a))+top*((.0276f+r-.09f*z)*Sin(a));
        const int n=66;
        (float z,float r)[] cross=[(-.021f,-.006f),(-.0187f,-.0012f),(-.0173f,.00019f),
            (-.0164f,.00076f),(-.014f,.0013f),(-.003f,.00144f),(-.0014f,.00074f),
            (-.0005f,.0001f),(.0002f,-.002f),(.00012f,-.0056f)];
        for(int i=0;i<cross.Length;i++){
            var row=cross[i];
            for(int k=0;k<=n;k++){
                float a=Tau*k/n;
                var p=Place(a,row.z,row.r);
                var along=(Place(a+.01f,row.z,row.r)-p).Normalized();
                var next=cross[Math.Min(i+1,cross.Length-1)];var prev=cross[Math.Max(i-1,0)];
                var normal=along.Cross(Place(a,next.z,next.r)-Place(a,prev.z,prev.r)).Normalized();
                int ix=hide.Vert(p,normal,new(a*.032f,row.z),shade);
                if(k*i>0)hide.SmartGrid(ix-n-2,ix-n-1,ix,ix-1);
            }
        }
        for(int j=0;j<2;j++){
            var welt=new Vector3[n+1];
            for(int k=0;k<=n;k++)
                welt[k]=Place(Tau*k/n,-.0167f+.015f*j,.0008f);
            edge.Tube(welt,.00076f,piping,6);
            for(int k=0;k<=n;k++)
                welt[k]=Place(Tau*k/n,-.0141f+.0104f*j,.00169f);
            Seam(silk,welt.AsSpan(0,n),.00381f,.000384f,woven);
        }
        if(luxury){
            var rivet=Place(PI*.5f,-.009f,.0016f);
            m["cabmetal"].Lathe(rivet,top,[(0,.007f),(.001f,.0072f),(.002f,.0066f),(.0038f,.0036f),(.004f,.0001f)],0x5d4939,28);
            edge.Torus(rivet,top,.0073f,.0008f,piping,28,5);
        }
    }

}
