using Godot;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

public readonly record struct PorchLight(float S,Vector3 Position,uint Colour,float Power,float Radius);

public sealed partial class Streaming
{
    sealed partial class Piece
    {
        public readonly List<PorchLight> Porches=[];
    }

    static void Lanterns(Piece p,float s,int id,Transform3D front,float door)
    {
        bool baker=id==18,inn=id==19;
        if(!baker&&!inn&&((int)s+id*17)%7>=4)return;
        void Local(Vector3 center,uint color,float factor,float radius)
            =>p.Porches.Add(new(s,front*center,color,factor,radius));
        void Sconce(float x,float h,float z,float factor)
        {
            var c=V(x,h,z);
            var shape=new Transform3D(front.Basis,front*c);
            p.Group.Place("porchLight",shape,Colors.White);
            Local(c+V(0,-.071f,.394f),0xffb767,factor,5.571f);
        }
        if(baker||inn){
            Local(V(baker?-4.902f:-5.065f,2.597f,.552f),0xffc971,1.18f,5.58f);
            for(int i=-1;i<=1;i+=2){
                if(baker)Local(V(i*2.611f,1.946f,-.187f),0xffc27a,1.293f,4.87f);
                else Local(V(i*3.217f,1.544f,.393f),0xffcb85,.213f,5.27f);
                Sconce(i*(baker?1.189f:1.324f),2.27f,.026f,baker?.87f:1.081f);
            }
            if(baker)Local(V(0,2.076f,-1.03f),0xffb36b,1.618f,4.521f);
        }else Sconce(door+((int)s%2==0?1:-1)*.883f,2.369f,.033f,.912f);
    }
}

public static partial class Town
{
    static Model PorchLight()
    {
        var model=new Model();
        var iron=model["black"];var brass=model["iron"];var pane=model["street_lamp"];
        const uint baseCol=0x33231a,gold=0x896132;
        Vector3 c=Z*.311f;
        iron.Lathe(c,Y,[(-.303f,.006f),(-.227f,.039f),(-.197f,.039f),(-.156f,.117f),(-.136f,.115f)],baseCol,6);
        iron.Lathe(c,Y,[(.143f,.162f),(.169f,.165f),(.23f,.056f),(.283f,.051f),(.311f,.015f)],baseCol,6);
        brass.Torus(c+Y*.151f,Y,.159f,.008f,gold,6,6);
        brass.Ellipsoid(c+Y*.303f,V(.028f,.039f,.028f),gold,10,6);
        for(int i=0;i<6;i++){
            Vector3 x=Heading(i*Tau/6);
            iron.Rod(c+x*.114f-Y*.147f,c+x*.149f+Y*.161f,.0095f,baseCol,5);
        }
        pane.Rod(c-Y*.14f,c+Y*.146f,.109f,0xffcf85,6,false,.146f);
        iron.Lathe(Y*.233f,Z,[(-.073f,.067f),(.026f,.118f),(.043f,.103f),(.075f,.058f)],baseCol,12);
        var scroll=new Vector3[12];
        for(int i=0;i<12;i++){
            float u=i/11f;
            scroll[i]=Y*(.209f+.131f*Sin(u*PI*.917f))+Z*(.042f+.263f*u);
        }
        iron.Tube(scroll,.016f,baseCol,8);
        return model;
    }
}
