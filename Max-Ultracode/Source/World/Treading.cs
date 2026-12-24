using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // Road triangles have a varying camber, wheel ruts and a dipped edge.
    // Calculate the same barycentric position for the loose stones and leaves.
    static Vector3 Wearing(Piece p,float s,float inward,int side)
    {
        var face=p.Road["road"];
        const int half=ContactPatch.HalfRows,n=half*2+1;
        float t=Math.Clamp((s-p.First)*.5f,0,Block/2f);
        int row=Math.Min(Block/2-1,(int)t);
        // A plate inserts extra rows on each side of its recess. Their true
        // stations are encoded in the second UV component. Stay inside the main
        // ribbon even when a slip road appends more vertices to the surface.
        s=Math.Clamp(s,p.First,p.First+Block);
        while(s>face.Tex[(row+1)*n].Y)row++;
        t=Sat((s-face.Tex[row*n].Y)/(face.Tex[(row+1)*n].Y-face.Tex[row*n].Y));
        float w=Lerp(face.Data[row*n].Y,face.Data[(row+1)*n].Y,t);
        float x=half+side*half*(1-Sat(inward/w));
        int j=Math.Min((int)x,n-2);x-=j;
        int idx=row*n+j;
        int mid=idx+(t>x?n:1);
        return (1-Max(t,x))*face.Points[idx]+Min(t,x)*face.Points[idx+n+1]+Abs(t-x)*face.Points[mid];
    }
    static Basis Camber(Piece p,float s,float inward,int side)
    {
        Vector3 l=Wearing(p,s,inward,side);
        Vector3 left=(Wearing(p,s,inward+.087f,side)-l)*-side;
        Vector3 z=s>p.First+.139f?Wearing(p,s-.12f,inward,side)-l:l-Wearing(p,s+.12f,inward,side);
        var up=z.Cross(left).Normalized();
        var axis=z.Normalized();
        return new(up.Cross(axis).Normalized(),up,axis);
    }
    static readonly string[] Debris=["chert0","chert1","chert2","chert3","chert4","chert5","beech0","beech1","beech2","beech3"];
    static void Dress(Materials mats,Instances items,Proximity cull)
    {
        var aggregate=mats.Tex("ballast.png");
        foreach(var role in new[]{"granular","sweepings"}){
            var surface=mats.Custom(role,role);
            surface.SetShaderParameter("freckle",mats.Tex("noise.png"));
            surface.SetShaderParameter("shingle",aggregate);
            surface.SetShaderParameter("water",mats.Tex("beading.png"));
            surface.SetShaderParameter("slope",mats.Tex("gravel_nr.png"));
        }
        foreach(var role in new[]{"road","earth"})mats.ShaderMat(role).SetShaderParameter("shingle",aggregate);
        for(int i=0;i<Debris.Length;i++){
            string key=Debris[i];
            Model kit=i<6?Chert(i):Shed(i-6);
            items.Add(key,kit,71,0,Godot.GeometryInstance3D.ShadowCastingSetting.On,VehicleArt.Fine);
            cull.Filter(key,items[key],i<6?37:49);
        }
    }
    static Model Chert(int type)
    {
        var kit=new Model();
        var grit=kit["sweepings"];Dice r=new(17631+type*458279);
        int amount=type<3?23:type==3?15:9;
        ReadOnlySpan<uint> shades=[0x3f3a38,0x524f4d,0x514f48,0x666260,0x736658,0x6a6561,0x847668,0x969084,0x393e3d,0x565956,0x786952,0x50443b,0x443f3a,0x303136,0x342f2b,0xb3a38d];
        for(int i=0;i<amount;i++){
            int steps=r.Pick(3)+5;
            float radius=r.Range(.0027f,.0118f)*(type<3?1:type==3?1.38f:2.06f);
            var u=Heading(r.Range(0,Tau))*radius;
            var v=Y.Cross(u)*r.Range(.37f,.997f);
            uint c=shades[r.Pick(shades.Length)];
            var p=V(r.Range(-.089f,.089f),0,r.Range(-.213f,.213f));
            var h=r.Range(.21f,.814f)*radius;
            var shift=u*r.Range(-.317f,.317f)-v*r.Range(-.27f,.16f);
            int k=grit.Count;
            for(int j=0;j<steps;j++){
                float angle=(j+r.Range(-.246f,.246f))*Tau/steps;
                var e=(u*Cos(angle)+v*Sin(angle))*r.Range(.748f,1.207f);
                var b=p+e-Y*.0028f;
                var a=p+shift+e*r.Range(.38f,.881f)+Y*h*r.Range(.65f,1.19f);
                var n=(e.Normalized()+.371f*Y).Normalized();
                grit.Vert(b,n,new(b.X,b.Z),Tint(c,.41f),new(0,.39f));
                grit.Vert(a,n.Lerp(Y,.566f).Normalized(),new(a.X,a.Z),Tint(c,r.Range(.77f,1.179f)),new(0,.874f));
            }
            int top=grit.Vert(p+shift+Y*h*1.14f,Y,new(p.X,p.Z),Tint(c,1.068f),new(0,1));
            for(int j=0;j<steps;j++){
                int a=k+2*j,b=k+2*((j+1)%steps);
                grit.SmartGrid(a,b,b+1,a+1);
                grit.Tri(top,a+1,b+1);
            }
        }
        return kit;
    }
    static Model Shed(int type)
    {
        var kit=new Model();var blade=kit["sweepings"];
        Dice r=new(4741236+type*73431);
        for(int k=0;k<(type==0?4:type==1?3:2);k++){
            var start=V(r.Range(-.064f,.052f),.0027f,r.Range(-.138f,.146f));
            float length=r.Range(.059f,.106f);
            bool oak=type==1||type==3;
            var u=Heading(r.Next()*Tau);var v=Y.Cross(u);
            float width=r.Range(.219f,.379f);
            uint color=Blend(0x72482c,0xc28b47,r.Next());
            int n=oak?30:14;
            var stress=r.Range(.081f,.23f);
            var bow=r.Range(-.139f,.153f);
            for(int j=0;j<=n;j++){
                float t=j/(float)n;
                float arc=Sin(PI*t);
                float rise=stress*(t*t*1.18f+.555f*arc);
                float sway=bow*arc;
                var along=start+length*(u*t+Y*rise+v*sway);
                for(int sign=-1;sign<=1;sign+=2){
                    float spread=width*(.036f+.967f*Pow(Max(.0f,arc),.666f))*(oak?.738f+.246f*Sin(t*32+sign*.55f):1+.067f*Cos(j*PI));
                    float cup=Max(-rise+.002f,-arc*.161f+.38f*stress+sign*.061f*Cos(13*t));
                    var p=along+v*spread*sign*length+Y*length*cup;
                    Vector3 normal=(Y-v*sign*cup*.97f-u*stress*t*1.834f).Normalized();
                    int b=blade.Vert(along,(Y+.373f*v*sign).Normalized(),new(.5f,t),color,new(1,1));
                    blade.Vert(p,normal,new(.5f+sign*.497f,t),Tint(color,.74f+r.Next()*.37f),new(1,.714f));
                    if(j>0)blade.SmartGrid(b-4,b-3,b+1,b);
                }
            }
            var tip=start-u*(length*.237f)+Y*r.Range(-.0015f,.007f);
            blade.Rod(tip,start,.0007f,0x734831,5,false,.00109f);
        }
        return kit;
    }
}
