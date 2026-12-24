using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;

public static partial class VehicleArt
{
    // Continuously rounded aluminium sections. Woven tangential normals on a
    // rolled corner keep the bright reflected horizon unbroken as the truck moves.
    static void Mould(Surface shell,Vector3 c,float w,float h,float r,uint tint,
                      ReadOnlySpan<(float z,float offset)> profile,int steps=9)
    {
        int ring=4*(1+steps);
        for(int j=0;j<profile.Length;j++){
            var (z,d)=profile[j];
            var (z0,d0)=profile[Math.Max(0,j-1)];
            var (z1,d1)=profile[Math.Min(profile.Length-1,j+1)];
            for(int i=0;i<ring;i++){
                int edge=i/(1+steps);
                float a=PI*.5f*(edge+(float)(i%(1+steps))/steps);
                Vector3 radial=V(Cos(a),Sin(a),0);
                Vector3 point=c+V((w-r)*(edge==1||edge==2?-1:1),(h-r)*(edge>=2?-1:1),z);
                Vector3 n=(radial*(z1-z0)-Z*(d1-d0)).Normalized();
                int q=shell.Vert(point+(r+d)*radial,n,new((float)i/ring,z),tint);
                if(j>0&&i>0)shell.SmartGrid(q-ring-1,q-ring,q,q-1);
            }
            if(j>0){
                int first=shell.Count-ring,last=shell.Count-1;
                shell.SmartGrid(last-ring,first-ring,first,last);
            }
        }
    }

    static void Tanks(Model m,TruckSpec t,Tractor type,int sign,float begin,float end)
    {
        var metal=m["brushed"];var black=m["enclosure"];var pipe=m["tow_iron"];
        var seal=m["rubber"];var dark=m["black"];var alloy=m["alloy"];
        bool longTank=sign>0;
        var n=X*sign;
        float usable=end-begin;
        float bottle=longTank?0:Min(.438f,usable*.293f);
        float len=usable-bottle-(longTank?.072f:.112f);
        float z=end-.039f-len*.5f;
        Vector3 c=V(.846f*sign,.629f,z);
        const float w=.327f,h=.326f,r=.119f;
        uint tint=type==Tractor.Veldra?0x94948eu:type==Tractor.Rovant?0x9d9c99u:0x898c8au;
        float l=len*.5f;
        Mould(metal,c,w,h,r,tint,[
            (-l,-.023f),(-l+.006f,-.009f),(-l+.017f,-.003f),(-l+.024f,0),
            (l-.024f,0),(l-.017f,-.003f),(l-.006f,-.009f),(l,-.023f)],12);
        // Rolled welds, pressed ends, drain plug and close-fitting straps.
        for(int j=-1;j<=1;j+=2){
            float cap=j*l;
            var endDie=new Die(c+Z*cap,X,Y,j*Z);
            var border=Die.Rectangle(-w,-h,w,h);
            endDie.Roll(metal,border,tint,[(.023f,0,.096f),(.048f,0,.082f),(.062f,-.009f,.073f),(.069f,-.011f,.069f)],10);
            endDie.Fill(metal,border,.069f,-.011f,.069f,tint,10);
            var weld=c+Z*((l-.047f)*j);
            Mould(metal,weld,w,h,r,0x93928d,[(-.007f,-.0002f),(-.0038f,.002f),(0,.0036f),(.0032f,.002f),(.007f,-.0002f)],9);
            var loop=c+Z*(j*(l-Min(.186f,len*.15f)));
            Mould(black,loop,w,h,r,0x2d3030,[(-.042f,-.001f),(-.04f,.008f),(.04f,.008f),(.042f,-.001f)]);
            uint band=type==Tractor.Rovant?0x848786u:0x555754u;
            Mould(metal,loop,w,h,r,band,[(-.032f,.007f),(-.031f,.013f),(-.028f,.015f),
                (.028f,.015f),(.031f,.013f),(.032f,.007f)]);
            var bracket=loop-Y*(h+.034f);
            pipe.Box(bracket-n*.052f,V(.663f,.052f,.103f),0x494945);
            pipe.Box(bracket-n*.323f+Y*.213f,V(.063f,.421f,.104f),0x474848);
            var anchor=bracket+n*.242f;
            pipe.Round(anchor+Y*.049f,V(.071f,.116f,.083f),.013f,0x51534f,2);
            Rivet(m,anchor+n*.036f+Y*.047f,n,.015f);
            Rivet(m,anchor-Y*.028f,-Y,.018f);
            if(j>0){
                var drain=endDie.At(sign*.039f,-.261f,.005f);
                metal.Rod(drain-Z*.026f,drain+Z*.013f,.029f,0x8c8576,14);
                Rivet(m,drain+Z*.013f,Z,.019f,0x776757);
            }
        }
        var filler=c+n*.269f+Y*.329f+Z*(len*.127f);
        ScrewCap(m,filler,(.59f*n+.8074f*Y).Normalized(),false);
        var neck=c+Y*.338f-n*.211f-Z*(len*.193f);
        pipe.Rod(neck-Y*.042f,neck,.044f,Iron,13);
        pipe.Tube([neck,neck+Y*.031f,neck+V(-.059f*sign,.066f,0),neck+V(-.173f*sign,.066f,.034f),
            neck+V(-.256f*sign,-.064f,.068f)],.014f,0x3f3f3c,8,true);
        if(!longTank){
            Vector3 p=V(.841f*sign,.667f,begin+bottle*.5f+.009f);
            black.Round(p,V(.632f,.52f,bottle),.06f,0x323336,5);
            black.Round(p+X*(sign*.034f),V(.596f,.489f,bottle-.061f),.058f,0x353639,3);
            var front=new Die(p+n*.329f,Z,Y,n);
            var corners=Die.Rectangle(-bottle*.362f,-.157f,bottle*.362f,.148f);
            black.Round(p+n*.299f,V(.068f,.401f,bottle*.771f),.028f,0x363739,4);
            front.Roll(black,corners,0x434646,[(0,.001f,.055f),(.026f,.02f,.031f),(.046f,.02f,.027f),(.053f,.007f,.019f)]);
            front.Fill(black,corners,.051f,.009f,.019f,0x2d2e30);
            seal.Round(p+Y*.117f+n*.249f,V(.141f,.247f,bottle*.839f),.028f,0x303133,3);
            var blue=p+n*.258f+Y*.259f;
            ScrewCap(m,blue,(.707f*n+.707f*Y).Normalized(),true);
            Stair(m,sign,p.Z-bottle*.467f,p.Z+bottle*.467f,1.228f,.409f,4,0xa39e94,false);
            var mount=p-Y*.298f;
            pipe.Round(mount,V(.633f,.053f,bottle*.88f),.016f,0x434442,2);
            for(int k=-1;k<=1;k+=2){
                var band=mount+n*.083f+Z*k*bottle*.296f;
                pipe.Rod(band,band-Y*.052f,.016f,0xb6aca1,6);
                Rivet(m,band-Y*.048f,-Y,.012f,Steel);
            }
        }
    }
    static void ScrewCap(Model m,Vector3 p,Vector3 axis,bool blue)
    {
        var rim=m["brushed"];var plastic=m["enclosure"];
        uint tint=blue?0x25639bu:0x252728u;
        float r=blue?.053f:.074f;
        var s=axis.Cross(Z).Normalized();
        rim.Torus(p-axis*.009f,axis,r*.953f,r*.062f,blue?0x303335u:0x75726du,32,5);
        rim.Lathe(p,axis,[(-.071f,r*.924f),(-.004f,r*.916f),(.001f,r),(.009f,r),(.009f,r*.772f),
            (.023f,r*.772f)],blue?0x46494bu:0xaaa79eu,23,false);
        plastic.Lathe(p,axis,[(.018f,.67f*r),(.021f,.996f*r),(.025f,1.044f*r),(.054f,1.044f*r),
            (.059f,.984f*r),(.061f,.823f*r),(.058f,.767f*r),(.058f,.001f)],tint,30);
        for(int j=0;j<14;j++){
            float a=Tau*j/14;
            var n=Cos(a)*s+Sin(a)*Z;
            var grip=p+n*r*1.022f+axis*.041f;
            plastic.Round(grip,V(.017f,.037f,.014f),.0042f,Tint(tint,.974f),1,new Basis(axis.Cross(n),axis,n));
        }
        rim.Rod(p+axis*.058f,p+axis*.062f,.0176f,blue?0x274370u:0x696961u,14);
        m["black"].Beam(p+axis*.063f+Z*.009f,p+axis*.063f-Z*.009f,.004f,.003f,0x161716,axis);
    }
}
