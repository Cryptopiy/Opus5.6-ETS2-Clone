using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public static partial class Nautical
{
    const uint Chalk=0xefe9de, AmberLine=0xcfa765, Mill=0x614637;
    public static void Coating(Materials mats)
    {
        void Surface(string key,int mode)
        {
            var m=mats.Custom(key,"cutter");
            m.SetShaderParameter("skin",mats.Tex("skrog.png"));
            m.SetShaderParameter("pitted",mats.Tex("glaze.png"));
            m.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
            m.SetShaderParameter("finish_type",mode);
        }
        Surface("strake",0);
        Surface("worn_paint",1);
        Surface("ironwork",2);
        var zinc=mats.Custom("quay_zinc","frostedzinc");
        zinc.SetShaderParameter("paint",mats.Tex("zinc.png"));
        zinc.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        var jetty=mats.Custom("pile","saltwood");
        jetty.SetShaderParameter("paint",mats.Tex("oak.jpg"));
        jetty.SetShaderParameter("wear",mats.Tex("skrog.png"));
        jetty.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        mats.Custom("potnet","potnet").SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        mats.Custom("layrope","layrope").SetShaderParameter("noise_tex",mats.Tex("noise.png"));
    }

    // Shape in metres in a right-handed local frame, bows at -Z. Parameter
    // v runs down from the sheerline to the garboard. All fittings and the
    // attachment points of the animated warps share these sections.
    readonly struct SheerPlan(int type)
    {
        public readonly int Type=type;
        public bool Dinghy=>Type==0;
        public float Length=>Type switch{0=>4.37f,1=>8.68f,3=>8.024f,_=>8.33f};
        public float Half=>Type switch{0=>.872f,1=>1.651f,3=>1.548f,_=>1.595f};
        public uint Paint=>Type  switch{0=>0xe9e5d7,1=>0xad3f32,3=>0x427166,_=>0x356886};
        public uint Rail=>Type switch{0=>0x963c2b,1=>0x342d2c,3=>0x35312d,_=>0x303838};
        public float Sheer(float u)=>Dinghy?.436f+.237f*Pow(1-u,3)+.076f*Pow(u,4):
            1.034f+.53f*Pow(1-u,3.8f)+.168f*Pow(u,4);
        public float Sole(float u)=>Dinghy?.064f+.118f*Pow(1-u,4)+.011f*u:
            .803f+.163f*Pow(1-u,4)+.032f*Pow(u,3);
        public Vector3 Edge(float u,float v,int side,float outboard=0)
        {
            float bow=Pow(1-u,Dinghy?4.6f:4.04f),aft=Pow(u,5f);
            float water=Pow(1-u,2.1f);
            float x=Half*(1-.984f*bow-(Dinghy?.248f:.161f)*aft);
            x*=1-v*(.131f+.37f*water)-Pow(v,4f)*.56f;
            float y=Lerp(Sheer(u),Dinghy?-.291f:-.918f,v);
            float z=Length*(u-.5f+v*(.074f*bow-.032f*aft));
            return V(side*Max(.005f,x+outboard),y,z);
        }
        public float Foot(float u)=>(Sheer(u)-Sole(u))/(Sheer(u)+(Dinghy?.291f:.918f));
        // Intersect a horizontal line with the inboard face. The same
        // stations as the loft are needed at the highly flared bow.
        public float Inboard(float z,float height)
        {
            int steps=Dinghy?23:32;
            float skin=Dinghy?.037f:.081f;
            Vector3 last=default;
            for(int i=0;i<=steps;i++){
                float u=(float)i/steps;
                var top=Edge(u,0,1,-skin);
                var heel=Edge(u,Foot(u),1,-skin);
                var point=heel.Lerp(top,Sat((height-heel.Y)/(top.Y-heel.Y)));
                if(z<=point.Z)return i==0?0:Lerp(last.X,point.X,Sat((z-last.Z)/(point.Z-last.Z)));
                last=point;
            }
            return 0;
        }
        public float At(float z)=>z/Length+.5f;
        public Vector3 Cleat(bool forward,int side)
        {
            float u=Dinghy?(forward?.022f:.942f):(forward?.126f:.941f);
            return Edge(u,0,side,Dinghy?-.018f:-.048f)+Y*(Dinghy?.063f:.123f);
        }
    }

    public static Vector3 Fairlead(int style,bool forward,int side)=>new SheerPlan(style).Cleat(forward,side);
    public static void Inshore(int style,out Model hull,out Model tackle)
    {
        SheerPlan form=new(style);
        hull=new Model();tackle=new Model();
        Plank(form,hull,tackle);
        if(form.Dinghy)Faering(form,hull,tackle);
        else{
            LaunchBridge(form,hull,tackle);
            FishingGear(form,hull,tackle);
        }
    }
    static void Plank(SheerPlan shape,Model hull,Model fine)
    {
        bool open=shape.Dinghy;
        int stations=open?23:32,rows=open?7:13;
        float cap=open?.031f:.054f,thick=open?.037f:.081f;
        uint bulwark=open?0xd9d3c4u:0x899aa0u;
        uint boot=open?0x48322cu:0x7d3529u;
        var wood=hull["strake"];var paint=hull["worn_paint"];
        var iron=fine["ironwork"];
        // Transverse loft. Split normals along each clinker lap only.
        for(int side=-1;side<=1;side+=2){
            int previous=-1;
            for(int j=0;j<rows;j++){
                float top=(float)j/rows,low=(j+1f)/rows;
                uint color=open&&j==0?shape.Rail:shape.Paint;
                float seed=Wrap(j*.814f+side*.417f,1);
                int start=wood.Count;
                for(int i=0;i<=stations;i++){
                    float a=(float)i/stations;
                    for(int h=0;h<2;h++){
                        float v=h==0?top:low;
                        Vector3 p=shape.Edge(a,v,side,h==0?0:cap*.166f);
                        Vector3 along=shape.Edge(Min(1,a+.001f),v,side)-shape.Edge(Max(a-.001f,0),v,side);
                        Vector3 down=shape.Edge(a,low,side)-shape.Edge(a,top,side);
                        var n=(along.Cross(down)*side).Normalized();
                        uint dye=p.Y<-.151f?boot:color;
                        int k=wood.Vert(p,n,new(seed+a*shape.Length/(open?1.38f:1.817f),(j+h+.017f)/11f),dye);
                        if(i>0&&h==1)wood.SmartGrid(k-3,k-1,k,k-2);
                    }
                }
                if(j>0){
                    for(int i=0;i<stations;i++){
                        int k=start+2*i;
                        wood.Quad(wood.Points[k],wood.Points[k+2],wood.Points[previous+2*i+3],wood.Points[previous+2*i+1],
                          Tint(color,.55f),-Y,.15f,.008f);
                    }
                }
                previous=start;
            }
            var gunwale=new Vector3[stations+1];
            var rubrail=new Vector3[stations+1];
            var bootstripe=new Vector3[stations+1];
            for(int i=0;i<=stations;i++){
                float a=i/(float)stations;
                gunwale[i]=shape.Edge(a,0,side,-.41f*thick);
                float bootV=(shape.Sheer(a)-.082f)/(shape.Sheer(a)+(open?.291f:.918f));
                rubrail[i]=shape.Edge(a,open?.038f:.213f,side,cap*.399f);
                bootstripe[i]=shape.Edge(a,bootV,side,.007f);
                if(i==stations)continue;
                float b=(i+1f)/stations;
                var lo=shape.Edge(a,shape.Foot(a),side,-thick);
                var hi=shape.Edge(b,shape.Foot(b),side,-thick);
                var p=shape.Edge(a,0,side,-thick);var q=shape.Edge(b,0,side,-thick);
                var heel=V(0,lo.Y,lo.Z);
                var toe=V(0,hi.Y,hi.Z);
                float scale=open?1.576f:2.127f;
                wood.Quad(p,q,hi,lo,bulwark,-X*side,(b-a)*shape.Length/scale,.33f,new(a*shape.Length/scale,.31f));
                for(int j=0;j<2;j++){
                    var tint=C(open?0xc0ad8bu:0xaa9879u);
                    var pt=j==0?lo:hi;
                    var mt=j==0?heel:toe;
                    wood.Vert(pt,Y,new(pt.Z/scale,pt.X/scale),tint*.608f);
                    var r=pt.Lerp(mt,.191f);
                    wood.Vert(r,Y,new(r.Z/scale,r.X/scale),tint);
                    int k=wood.Vert(mt,Y,new(mt.Z/scale,0),tint);
                    if(j==1){
                        wood.SmartGrid(k-5,k-4,k-1,k-2);
                        wood.SmartGrid(k-4,k-3,k,k-1);
                    }
                }
                if(i%2==1){
                    var top=p-Y*.009f-X*side*.012f;
                    var bot=lo-X*side*.02f;
                    fine["worn_paint"].Beam(bot,top,cap*1.21f,cap*1.57f,bulwark,X);
                    if(!open)iron.Rod(bot-Y*.027f,top,.019f,0x8c8672,7);
                }
            }
            paint.Tube(gunwale,cap*1.24f,open?0xdedaccu:0xb1b5b2u,8,true);
            hull["rubber"].Tube(rubrail,cap*.713f,open?0x413731u:0xc2bdb2u,7,true);
            if(!open)paint.Tube(bootstripe,.035f,0xd4c8b3,5);
            for(int j=0;j<2;j++){
                var p=shape.Cleat(j==0,side);
                float f=open?.53f:1;
                iron.Rod(p-Y*(f*.114f),p-Y*(f*.071f),.131f*f,0x544d42,10);
                iron.Rod(p-Y*(f*.091f),p+Y*(f*.026f),.084f*f,0x857867,10);
                iron.Rod(p+Y*(f*.02f),p+Y*(f*.061f),.112f*f,0xa48d76,10);
                var coil=fine["layrope"];
                for(int k=0;k<2;k++)coil.Torus(p+Y*(-.049f+k*.031f)*f,Y,.101f*f,.018f*f,AmberLine,15,5);
            }
        }
        for(int j=0;j<2;j++){
            float u=j;
            int sign=j*2-1;
            var a=shape.Edge(u,0,-1);
            var b=shape.Edge(u,0,1);
            var v=shape.Foot(u);
            var d=shape.Edge(u,v,-1);
            var e=shape.Edge(u,v,1);
            paint.Quad(a,b,e,d,bulwark,-Z*sign);
            paint.Rod(a,b,cap*1.322f,Chalk,8);
            for(int k=0;k<rows;k++){
                float top=k/(float)rows,bot=(k+1f)/rows;
                var t=shape.Edge(u,top,1);
                uint c=t.Y<-.02f?boot:k==0&&open?shape.Rail:shape.Paint;
                var offset=Z*thick*sign;
                wood.Quad(shape.Edge(u,top,-1)+offset,t+offset,
                    shape.Edge(u,bot,1)+offset,shape.Edge(u,bot,-1)+offset,
                    c,Z*sign,shape.Half*1.22f,1/11f,new(.412f,k/11f));
                for(int m=-1;m<=1;m+=2){
                    var p=shape.Edge(u,top,m);var q=shape.Edge(u,bot,m);
                    paint.Quad(p,p+offset,q+offset,q,c,X*m);
                }
            }
            paint.Quad(a,b,b+Z*sign*thick,a+Z*sign*thick,Chalk,Y);
            if(j==0){
                var tip=shape.Edge(0,0,0)+Y*cap*2;
                paint.Beam(shape.Edge(0,1,0),tip,cap*2.15f,thick*1.77f,Chalk,Z);
            }
        }
    }
}
