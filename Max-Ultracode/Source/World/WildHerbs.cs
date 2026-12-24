using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using Cast=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public static partial class Botany
{
    internal static readonly string[] FlowersWild=["straw","awning","finebent","cheatgrass","yellowcup",
        "seedball","yarrow","wildthyme","ribwort"];
    internal static void LowHerbs(Materials mats,Instances shapes,Proximity detail)
    {
        mats.Custom("smallweed","smallweed");
        for(int i=0;i<FlowersWild.Length;i++){
            string key=FlowersWild[i];
            Model m=new();
            var parts=new Sprig(m["smallweed"],i);
            if(i<4)parts.Panicles(i);
            else if(i<6)parts.Dandelion(i==5);
            else if(i<8)parts.Umbels(i==7);
            else parts.Rosette(14,.108f,.0152f,.104f,false);
            shapes.Add(key,m,64,0,Cast.On,VehicleArt.Fine,.058f);
            detail.Filter(key,shapes[key],37);
        }
    }

    sealed class Sprig
    {
        Dice r;
        readonly Surface g;
        public Sprig(Surface plant,int i){g=plant;r=new Dice(450791+i*7781);}
        uint Pale(float t)=>Blend(0x505c27,0xd1ae62,t);
        void Stem(Vector3 a,Vector3 b,float w,float narrow,uint colour)
        {
            var axis=(b-a).Normalized();
            var side=axis.Cross(X).Normalized();
            for(int j=0;j<2;j++){
                var n=axis.Cross(side).Normalized();
                var normal=(n*.81f+Y*.64f).Normalized();
                int k=g.Vert(a-side*w,normal,new(.07f,.27f),colour);
                g.Vert(a+side*w,normal,new(.93f,.27f),colour);
                g.Vert(b+side*narrow,normal,new(.93f,.27f),colour);
                g.Vert(b-side*narrow,normal,new(.07f,.27f),colour);
                g.Grid(k,k+1,k+2,k+3);
                side=n;
            }
        }
        void Sprout(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 side,float w,uint green,uint tip,int count=4,bool teeth=false)
        {
            int k=g.Count;
            float twist=r.Range(-.44f,.809f);
            for(int j=0;j<=count;j++){
                float s=j/(float)count,t=1-s;
                var m=t*t*t*a+3*s*t*t*b+3*s*s*t*c+s*s*s*d;
                var f=(t*t*(b-a)+2*s*t*(c-b)+s*s*(d-c)).Normalized();
                var across=side.Rotated(f,s*twist);
                var face=across.Cross(f).Normalized();
                if(face.Y<0)face=-face;
                var n=(face+.69f*Y).Normalized();
                float width=w*(teeth?.219f+.87f*Sin(s*2.9f):1.039f-.674f*s-.35f*s*s);
                if(teeth&&j%2==1)width*=.517f;
                if(j==count)width=0;
                var u=across*width;
                uint tone=Blend(green,tip,s*.364f+.636f*s*s);
                if(j<count){
                    g.Vert(m-u,n,new(0,.14f),tone);
                    g.Vert(m+u,n,new(1,.14f),Tint(tone,.916f));
                }else g.Vert(m,n,new(.5f,.14f),tone);
                if(j==0)continue;
                int h=k+2*(j-1);
                if(j==count)g.Tri(h,h+1,h+2);
                else g.Grid(h,h+1,h+3,h+2);
            }
        }
        public void Rosette(int count,float len,float w,float h,bool teeth)
        {
            float tilt=r.Range(-.47f,.23f);
            for(int i=0;i<count;i++){
                var d=Heading(i*2.4f+r.Range(-.35f,.35f));
                var side=d.Cross(Y).Normalized();
                var q=d*r.Range(.003f,.012f)-Y*.011f;
                float inward=i/(float)count;
                var end=q+d*(len*r.Range(.69f,1.08f)*(1-.577f*inward));
                var up=Y*h*r.Range(.74f,1.26f);
                var tip=end+up*(.24f+.77f*inward)+Y*(.024f*tilt*d.X);
                uint main=Blend(0x49602b,0x939348,r.Next());
                Sprout(q,q+up*.64f,end+up*(.294f+inward),tip,side,w*r.Range(.59f,1),
                    Tint(main,.56f),Blend(main,0xaca64f,.344f),teeth?12:7,teeth);
            }
        }
        void Corn(Vector3 baseAt,Vector3 tail,Vector3 width,uint tone)
        {
            var n=width.Cross(tail-baseAt).Normalized();
            n=(Y*.81f+n*.557f).Normalized();
            var mid=tail.Lerp(baseAt,.557f);
            int k=g.Vert(baseAt,n,new(.5f,1),Tint(tone,.54f));
            g.Vert(mid+width,n,new(1,1),tone);
            g.Vert(tail,n,new(.5f,1),Blend(tone,0xefd591,.31f));
            g.Vert(mid-width,n,new(0,1),Tint(tone,.86f));
            g.Grid(k,k+1,k+2,k+3);
        }
        public void Panicles(int type)
        {
            bool dry=type==0||type==3;
            float lean=type==1?.162f:type==3?.224f:.096f;
            float height=type==0?.173f:type==1?.311f:type==2?.253f:.395f;
            for(int i=0;i<27;i++){
                var a=Heading(r.Range(0,Tau));var side=a.Cross(Y);
                var root=a*r.Range(.003f,.076f)-Y*.029f;
                float h=height*r.Range(.29f,.95f);
                var end=root+Y*h+a*lean*r.Range(.4f,1.21f);
                float hang=height*r.Range(-.48f,.139f);
                uint green=Pale(dry?r.Range(.391f,.84f):r.Range(.01f,.399f));
                var tip=Blend(green,0xdfbb6d,dry?.587f:.319f);
                Sprout(root,root+Y*h*.82f,end-a*.053f+Y*h*.343f,end+Y*hang,side,r.Range(.0014f,.0047f),Tint(green,.79f),tip,5);
            }
            int amount=type==0?2:type==1?4:3;
            for(int i=0;i<amount;i++){
                var a=Heading(r.Range(-PI,PI));var side=a.Cross(Y);
                var root=a*r.Range(.001f,.06f)-Y*.026f;
                float h=height*r.Range(.92f,1.36f);
                float bow=lean*r.Range(.38f,1.18f);
                Vector3 Knee(float t)=>root+Y*h*(1.17f*t-.17f*t*t)+a*bow*t*t;
                uint green=Pale(dry?.86f:r.Range(.329f,.62f));
                Stem(root,Knee(.337f),.0014f,.00112f,Tint(green,.86f));
                Stem(Knee(.337f),Knee(.681f),.00114f,.00095f,green);
                Stem(Knee(.681f),Knee(1),.00096f,.00067f,green);
                var crown=Knee(1);
                var reach=a*r.Range(.018f,.082f)+Y*(type==3?.014f:.089f);
                Stem(crown,crown+reach,.00073f,.00019f,green);
                for(int j=0;j<7;j++){
                    var b=crown+reach*(j*.141f);
                    var d=Heading(2.4f*j);
                    var stalk=reach*.39f+d*r.Range(.005f,.023f);
                    var tip=b+stalk;
                    Stem(b,tip,.00057f,.00028f,green);
                    var ear=reach*.16f+Y*(type==3?-.021f:.004f);
                    uint tawny=Blend(0x988144,0xe4b975,r.Next());
                    Corn(tip-stalk*.07f,tip+ear,d.Cross(Y)*.0021f,tawny);
                    Corn(tip-stalk*.396f,tip-stalk*.224f+ear,side*.00176f,Tint(tawny,.82f));
                }
            }
        }
        public void Dandelion(bool pappus)
        {
            Rosette(12,.118f,.015f,.088f,true);
            for(int i=0;i<(pappus?1:3);i++){
                var direction=Heading(i*2.4f);
                var root=direction*.009f-Y*.013f;
                var mid=root+direction*.016f+Y*.097f;
                var top=root+Y*(pappus?.337f:r.Range(.138f,.298f))+direction*r.Range(.047f,.097f);
                Stem(root,mid,.00231f,.00171f,0x788333);
                Stem(mid,top,.00177f,.00148f,0x8c9734);
                if(pappus){
                    for(int j=0;j<93;j++){
                        float ny=-.91f+1.91f*j/93f;
                        var axis=Heading(j*2.4f)*Sqrt(1-ny*ny)+Y*ny;
                        var a=top+axis*.0189f;
                        var cross=axis.Cross(Y).Normalized();
                        Corn(top+axis*.005f,a,cross*.00064f,0x988368);
                        Corn(a-cross*.0037f,a+cross*.0037f,axis.Cross(cross)*.0021f,0xe0d5c4);
                    }
                    g.Ellipsoid(top,V(.007f,.007f,.007f),0x6f5842,7,5);
                }else{
                    for(int j=0;j<36;j++){
                        float f=j/36f;
                        var d=Heading(2.4f*j);
                        var end=top+d*(.022f-.011f*f)+Y*(.004f+f*.009f);
                        Corn(top,end,d.Cross(Y)*.00295f,Blend(0xe4a319,0xffdb21,r.Next()));
                        if(j<7)Corn(top-Y*.014f,top+d*.016f,d.Cross(Y)*.0041f,0x878532);
                    }
                    g.Ellipsoid(top+Y*.006f,V(.0102f,.0062f,.0102f),0xd99309,8,4);
                }
            }
        }
        public void Umbels(bool violet)
        {
            float size=violet?.49f:1;
            var centre=Heading(.31f)*.057f;
            var root=-Y*.017f;
            Vector3 Joint(float t)=>root+size*(Y*.33f*t+centre*(1.36f*t-.36f*t*t));
            if(violet)Rosette(8,.078f,.008f,.041f,false);
            for(int i=0;i<4;i++){
                float s=i*.25f;
                Stem(Joint(s),Joint(s+.25f),.00177f,.00121f,0x596a23);
                var baseAt=Joint(s+.16f);
                for(int j=0;j<2;j++){
                    var along=Heading(i*2.4f+j*PI)*size;
                    var side=along.Cross(Y);
                    var leaf=baseAt+along*.063f+Y*(.037f*size);
                    Stem(baseAt,leaf,.00067f,.00023f,0x747936);
                    for(int k=0;k<8;k++){
                        var d=baseAt.Lerp(leaf,k*.119f);
                        Corn(d,d+along*.014f+side*(k%2==0?.012f:-.012f)+Y*.004f,along*.0036f,0x667936);
                    }
                }
            }
            int n=violet?7:13;
            for(int j=0;j<n;j++){
                float t=j/(float)n;
                var up=Heading(j*2.4f);
                var baseAt=Joint(.811f-.319f*t);
                var bloom=Joint(1)+up*(.057f*Sqrt(t)*size)-Y*(.023f*t+.008f*r.Next());
                if(violet)bloom-=Y*r.Range(.008f,.073f);
                var elbow=baseAt.Lerp(bloom,.641f)+up*.021f*size;
                Stem(baseAt,elbow,.0012f,.00084f,0x6f7323);
                Stem(elbow,bloom,.00086f,.00055f,0x80873e);
                for(int k=0;k<6;k++){
                    var d=Heading(k*2.4f);
                    var end=bloom+d*.0092f+Y*(.009f-.001f*k);
                    Corn(bloom,end,d.Cross(Y)*.00096f,0x798124);
                    uint ivory=violet?Blend(0x9b69a9,0xc0a1db,r.Next()):Blend(0xdacdbb,0xfff7dc,r.Next());
                    for(int b=0;b<3;b++){
                        var a=Heading((k+b*2.1f)*1.17f);
                        Corn(end-a*.002f,end+a*.0046f+Y*.002f,a.Cross(Y)*.00278f,ivory);
                    }
                    Corn(end-Y*.0001f,end+Y*.0026f,d*.002f,violet?0x853c6cu:0xc38d44u);
                }
            }
        }
    }
}
