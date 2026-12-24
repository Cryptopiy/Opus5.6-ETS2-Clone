using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static System.MathF;

namespace Kammweg;
public static partial class Cattle
{
    // The points with visibility come from the smooth union of the whole
    // torso, head, legs and neck. Keep individual weight fields on the
    // foreleg and cheek so that the chin clears the knees when it grazes.
    static Model Near(int lod)
    {
        Model model=new();
        var a=model["piebald"];
        string suffix=lod==0?"":lod.ToString();
        using(var reader=new System.IO.BinaryReader(new System.IO.MemoryStream(
            Godot.FileAccess.GetFileAsBytes("res://Textures/simmental"+suffix+".dat")))){
            int count=reader.ReadInt32(),tri=reader.ReadInt32();
            Vector3 Vec()=>V(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            for(int i=0;i<count;i++){
                var p=Vec();var normal=Vec();float sky=reader.ReadSingle();
                float throat=S(.48f,1.215f,p.Y);
                float fore=S(.658f,.894f,p.Y);
                float k=S(Lerp(.653f,.373f,throat),Lerp(1.001f,.897f,throat),p.X)*fore;
                if(p.X>.898f)k=Max(k,S(.846f,.921f,p.X));
                a.Vert(p,normal,new(sky,1),Ivory,new(k,1));
            }
            for(int i=0;i<tri;i++)a.Tri(reader.ReadInt32(),reader.ReadInt32(),reader.ReadInt32());
        }
        if(lod!=0){
            Outline(a,lod);
            return model;
        }
        Hooves(a);
        Hips(a);
        Switch(a);
        Muzzle(a);
        for(int side=-1;side<=1;side+=2){
            Horn(a,side);
            Auditory(a,side);
            Eye(a,side);
        }
        Forelock(a);
        Bell(a);
        return model;
    }

    static void Outline(Surface a,int lod)
    {
        bool far=lod==2;
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<2;j++){
                float x=j==0?.453f-.088f*s:-.748f+.077f*s;
                a.Rod(V(x+.02f,-.004f,.191f*s),V(x+.01f,.098f,.191f*s),.079f,0x423629,far?6:9,true,.062f);
            }
        }
        a.Ellipsoid(V(-.551f,.614f,0),V(.245f,.193f,.163f),0xc88f76,far?8:13,far?6:9);
        int start=a.Count;
        Muscle(a,far?5:7,[(1.387f,-.809f,0,.052f,.041f),(1.344f,-.939f,0,.03f,.027f),
            (1.216f,-.978f,0,.023f,.021f),(.651f,-.958f,0,.017f,.018f),
            (.436f,-.983f,0,.046f,.054f),(.246f,-.989f,0,.009f,.012f)],Ivory);
        Label(a,start,0,3);
        start=a.Count;
        for(int side=-1;side<=1;side+=2){
            if(!far)a.Ellipsoid(V(1.34f,1.486f,.174f*side),V(.031f,.02f,.017f),0x241711,7,5,RY(.46f*side));
            var ear=V(1.07f,1.571f,.257f*side);
            a.Ellipsoid(ear,V(.031f,.066f,.124f),0x985e3a,far?6:9,far?4:6,RX(.134f*side));
            a.Rod(V(1.143f,1.642f,.087f*side),V(1.153f,1.728f,.217f*side),.042f,0xb8a584,far?5:7,false,.029f);
            a.Rod(V(1.153f,1.728f,.217f*side),V(1.198f,1.831f,.254f*side),.029f,0x8c704a,far?5:7,true,.008f);
        }
        int count=far?16:31;
        for(int k=0;k<count;k++){
            float u=k*Tau/count,v=(k+1)*Tau/count;
            Vector3 Pin(float t,float shift)=>V(.978f+shift-Cos(t)*.033f,1.314f+.248f*Cos(t)+.59f*shift,(.171f-.39f*shift)*Sin(t));
            a.Quad(Pin(u,-.033f),Pin(u,.033f),Pin(v,.033f),Pin(v,-.033f),0x5c3122,V(0,Cos(u),Sin(u)));
        }
        Label(a,start,1,0);
        start=a.Count;
        a.Rod(V(1.011f,.915f,0),V(1.011f,1.061f,0),.068f,0xbd8f4b,far?6:9,true,.049f);
        Label(a,start,1,4);
    }
    static void Hooves(Surface a)
    {
        for(int side=-1;side<=1;side+=2){
            for(int j=0;j<2;j++){
                float at=j==0?.453f-.088f*side:-.748f+.077f*side;
                float z=(j==0?.183f:.193f)*side;
                for(int l=-1;l<=1;l+=2){
                    Vector3 root=V(at+.019f,.004f,z+l*.032f);
                    var b=RY(-l*.088f);
                    int start=a.Count;
                    int sides=13;
                    for(int i=0;i<4;i++){
                        float w=i==3?.025f:.036f;
                        float length=i==3?.056f:i==2?.073f:.085f;
                        float h=i==3?.094f:i==2?.066f:i==1?.019f:-.012f;
                        var center=root+Y*h-X*(h*.279f);
                        for(int k=0;k<sides;k++){
                            float ang=k*Tau/sides;
                            float x=Cos(ang),u=Sin(ang);
                            var radial=b*V(length*x,0,u*w*(1-.141f*x));
                            var face=(b*V(.49f*x,i==3?.72f:i==2?.31f:.043f,u)).Normalized();
                            var tone=i==3?0x9c8b6fu:i==2?0x635346u:i==1?0x463c32u:0x302a23u;
                            a.Vert(center+radial,face,new(h,.5f),tone);
                        }
                        if(i==0)continue;
                        for(int k=0;k<sides;k++){
                            int id=start+i*sides+k,after=start+i*sides+(k+1)%sides;
                            a.SmartGrid(id-sides,id,after,after-sides);
                        }
                    }
                    var peak=root+Y*.102f-X*.022f;
                    int index=a.Vert(peak,Y,new(0,0),0x6a5645);
                    for(int k=0;k<sides;k++)a.Tri(index,start+sides*3+(k+1)%sides,start+sides*3+k);
                    a.Ellipsoid(V(at-.073f,.129f,z+.023f*l),V(.018f,.024f,.012f),0x735a47,9,5,RZ(-.483f));
                }
            }
        }
    }

    static void Hips(Surface skin)
    {
        int begin=skin.Count;
        var bag=new Surface();
        Contour(bag,19,[
            (-.847f,.783f,.713f,.021f),(-.814f,.796f,.632f,.054f),(-.734f,.788f,.525f,.097f),
            (-.676f,.79f,.488f,.113f),(-.62f,.76f,.432f,.153f),(-.526f,.729f,.421f,.169f),
            (-.456f,.698f,.437f,.163f),(-.385f,.672f,.489f,.131f),(-.346f,.644f,.554f,.104f),
            (-.288f,.631f,.586f,.061f),(-.257f,.634f,.622f,.023f)],0xcd9e85);
        bag.SmoothNormals();
        skin.Append(bag,Transform3D.Identity,Colors.White);
        for(int side=-1;side<=1;side+=2)for(int j=0;j<2;j++){
            var baseP=V(-.602f+j*.124f,.453f,.079f*side);
            var axis=V(-.046f+j*.133f,-1,.123f*side).Normalized();
            skin.Ellipsoid(baseP+Y*.048f,V(.077f,.073f,.062f),0xc89577,15,8);
            skin.Lathe(baseP,axis,[(0,.044f),(.019f,.027f),(.042f,.019f),(.075f,.016f),(.083f,.012f),(.088f,.002f)],0xbc8065,9);
        }
        Label(skin,begin,0,6);
    }

    static void Switch(Surface a)
    {
        var tail=new Surface();
        Muscle(tail,12,[
            (1.411f,-.772f,0,.063f,.05f),(1.389f,-.869f,0,.04f,.035f),
            (1.351f,-.918f,0,.031f,.032f),(1.304f,-.951f,0,.028f,.033f),
            (1.226f,-.978f,0,.023f,.024f),(1.086f,-.989f,.002f,.021f,.02f),
            (.837f,-.976f,.009f,.018f,.017f),(.66f,-.955f,.005f,.017f,.015f),
            (.61f,-.956f,.004f,.02f,.017f),(.557f,-.974f,0,.028f,.024f),
            (.492f,-.985f,-.007f,.041f,.029f),(.415f,-.979f,-.011f,.027f,.035f),
            (.353f,-.989f,-.008f,.018f,.029f),(.279f,-.979f,-.009f,.005f,.008f)],0xd6c197);
        tail.SmoothNormals();
        int at=a.Count;
        a.Append(tail,Transform3D.Identity,Colors.White);
        var r=new Dice(681932);
        for(int k=0;k<111;k++){
            float z=r.Range(.009f,.061f),angle=k*2.399963f;
            float fall=r.Range(.282f,.483f);
            var lateral=Heading(angle);
            var tangent=lateral.Cross(Y)*r.Range(.0011f,.0049f);
            uint tone=Blend(0x9b8064,0xe3cd9d,r.Next());
            for(int i=0;i<=7;i++){
                float t=i/7f;
                var dir=lateral.Rotated(Y,.39f*Sin(t*7+angle));
                var p=V(-.958f-t*.031f,.687f-t*fall,0)+dir*z*(.17f+1.106f*Sin(t*3.1f))+
                    X*(.012f*Sin(11*t+angle)*t);
                var w=tangent*(1.17f-.99f*t*t);
                int ix=a.Vert(p-w,dir,new(t,0),tone);
                a.Vert(p+w,dir,new(t,1),tone);
                if(i>0)a.SmartGrid(ix-2,ix-1,ix+1,ix);
            }
        }
        Label(a,at,0,3);
    }
}
