using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.HighCoast;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public sealed partial class Pilotage
{
    // Cut a second surveyed headland around the upper inlet. Layering a
    // real shoulder of gneiss here avoids extending each small coastal notch
    // into an artificial groove up the escarpment.
    void Headwater(Materials mats,Instances models)
    {
        var coast=new HighCoast(true);
        coast.Build(narrows,mats);
        var r=new Dice(19437421);
        var body=new Model();
        for(int i=0;i<3200;i++){
            float v=r.Range(-2010,-226);
            for(float u=-1279;u>=-1890;u-=3.17f){
                float h=coast.Elevation(u,v);
                if(h<.24f)continue;
                if(r.Coin(.57f))break;
                float size=r.Range(1.48f,7.23f);
                var extent=V(r.Range(.84f,1.77f),r.Range(.36f,.91f),1.12f)*size;
                Stones(body,Out(u+.54f*size,v,Min(h,1.57f)-extent.Y*.62f),extent,Rot(r.Range(-.57f,.24f),
                    -.74f+r.Range(-.28f,.42f),r.Range(-.08f,.51f)),i);
                break;
            }
        }
        body.Put(narrows,mats,"Rock terraces",default,16).CastShadow=Shadow.Off;
        Reef(mats,models,new(-1197,-1252,16.2f,58.4f,38.2f,-1.23f,15));
        Reef(mats,models,new(-1023,-1111,10.6f,42.4f,24.8f,-.79f,16));
        Reef(mats,models,new(-1533,-940,6.3f,56,19.1f,.77f,17));
    }
    void Reef(Materials mats,Instances models,Head bar)
    {
        Model shelf=new();
        IsletTerrain(shelf,bar);
        var r=new Dice(4668*bar.Key);
        var growth=new Scatter();
        int placed=0;
        for(int i=0;i<472;i++){
            float a=r.Range(-PI,PI);
            float reach=bar.Width*Sqrt(r.Next());
            var p=bar.Cell(Cos(a)*reach,Sin(a)*reach*bar.Depth/bar.Width);
            if(p.Y< -3.1f)continue;
            if(p.Y>3.64f&&Fbm(p,17)>.422f&&placed<(bar.Key==15?16:7)&&r.Coin(.45f)){
                float scale=r.Range(.51f,1.64f);
                var b=RY(-.38f+r.Range(-.81f,.46f))*Basis.FromScale(Vector3.One*scale);
                growth.Place(Botany.Salt[r.Pick(4)],p-Y*.29f,b,Blend(0x9ca893,0xeae3bc,r.Next()));
                placed++;continue;
            }
            if(p.Y> Min(10,bar.MaxY*.46f))continue;
            float k=r.Range(.65f,3.54f)*(1.2f-S(0,8,p.Y)*.33f);
            Vector3 extent=V(r.Range(1.05f,1.87f),r.Range(.51f,1.16f),r.Range(.78f,1.16f))*k;
            Stones(shelf,p-Y*extent.Y*.443f,extent,Rot(r.Range(-.27f,.14f),bar.Angle+r.Range(-.44f,.13f),r.Range(-.04f,.6f)),i*252);
        }
        shelf.Put(narrows,mats,"Tidal skerry "+bar.Key,default,16).CastShadow=Shadow.Off;
        models.Put(narrows,growth);
    }
}
