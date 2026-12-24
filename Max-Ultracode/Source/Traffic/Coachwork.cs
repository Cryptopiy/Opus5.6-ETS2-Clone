using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class MotorWorks
{
    bool Compact=>kind is Vehicle.Compact or Vehicle.DamageCar;
    bool Estate=>kind is Vehicle.Estate or Vehicle.Police;
    bool Constable=>kind==Vehicle.Police;
    bool Utility=>kind==Vehicle.Utility;
    bool Saloon=>kind==Vehicle.Saloon;
    bool Van=>kind is Vehicle.Panel or Vehicle.DamageVan;
    float Cowl=>Van?-2.116f:Compact?-1.31f:Saloon?-.998f:Utility?-1.246f:-1.109f;
    float Tailgate=>Van?E-.159f:Saloon?1.83f:Compact?E-.296f:E-.312f;
    float WindTop=>Van?-1.382f:Compact?-.38f:Saloon?-.012f:Utility?-.392f:-.263f;
    float BootTop=>Van?E-.24f:Saloon?.933f:Compact?1.234f:Utility?1.499f:1.757f;
    float Rocker=>Van?.267f:Utility?.238f:Compact?.174f:.163f;
    float Bow=>Van?.288f:Utility?.378f:Compact?.361f:Saloon?.423f:.393f;
    float Stern=>Van?.163f:Compact?.242f:Utility?.28f:.302f;
    float ArchR=>R+(Utility?.065f:Van?.044f:Compact?.042f:.033f);
    float ArchGap=>Van?.061f:Utility?.077f:.044f;
    float Lip=>Van?.058f:Utility?.062f:Compact?.023f:.02f;
    float Park()=>Compact?.949f:Saloon?.928f:Van?1.284f:Utility?1.086f:.946f;
    float NoseTop=>Compact?.755f:Utility?.919f:Van?1.102f:Saloon?.714f:.764f;
    float TailTop=>Compact?1.014f:Utility?1.144f:Van?1.302f:Saloon?.872f:.967f;
    float Edge(int end)=>end<0?F+Bow:E-Stern;
    float Elbow(float z)
    {
        float c=Park(),rise=Compact?.134f:Saloon?.084f:Van?.024f:Utility?.103f:.079f;
        float a=Lerp(NoseTop,c,S(Edge(-1)-.327f,Cowl+.219f,z));
        a+=rise*S(Cowl-.07f,Tailgate,z);
        float fall=S(Tailgate-(Saloon?.17f:.524f),Edge(1)+.117f,z);
        return Lerp(a,TailTop,fall);
    }
    static float CrownStep(float u,float centre,float radius)
        =>S(centre-radius,centre,u)*S(centre+radius,centre,u);
    float Crest(float z)
    {
        float c=Elbow(z);
        return c-(Van?.193f:.106f)+S(Cowl,Tailgate,z)*.021f;
    }
    float SkinWidth(float y,float z)
    {
        float h=Elbow(z);
        float u=Sat((y-Rocker)/(h-Rocker));
        float corner=Max(S(A-.116f,Edge(-1),z),S(B+.084f,Edge(1),z));
        float edge=Max(S(Edge(-1)+.24f,Edge(-1),z),S(Edge(1)-.278f,Edge(1),z));
        float arc=Min(Abs(z-A),Abs(z-B));
        float flare=S(ArchR+.314f,ArchR-.092f,arc);
        float sill=CrownStep(u,.24f,.157f);
        float line=CrownStep(y,Crest(z),.069f);
        float hollow=(Van?.019f:.032f)*(1-.898f*flare)*S(.841f,.286f,u);
        float hip=flare*S(.226f,.91f,u)*.011f;
        float inset=Van?.024f:Compact?.059f:Saloon?.073f:.069f;
        return W-hollow-.069f*S(.138f,0,u)-inset*S(.815f,1,u)
            +hip+.01f*line-.009f*sill-.042f*corner-.013f*edge-.012f*S(.714f,.28f,u);
    }
    float Deck(float z,float x=0)
    {
        float y=Elbow(z);
        float t=Sat(Abs(x)/SkinWidth(y,z));
        float ridge=Lerp(.672f,.779f,S(Edge(-1),Cowl,z));
        float taper=Van?.035f:Saloon?.054f:Compact?.067f:.059f;
        return y+taper*(1-Pow(t,2.1f))+.024f*S(1,.861f,t)
            +(.013f*CrownStep(t,ridge,.121f)-.006f*CrownStep(t,ridge-.109f,.099f))*S(Cowl+.156f,Cowl-.194f,z);
    }
    Vector3 Side(int sign,float z,float y,float extra=0)=>V(sign*(SkinWidth(y,z)+extra),y,z);

    // Perimeter coordinate, measured from the middle of either bumper. A regular
    // tangent connects the broad frontal area, the curved end and a side return.
    // Lamp mouldings, inlets and the bumper have a common coordinate system.
    const float Tangent=1.169f;
    Vector3 Face(int end,float portion,float y,float lift=0)
    {
        float u=Abs(portion),side=Sign(portion);
        float z=Edge(end);
        float radius=end<0?Bow:Stern;
        float width=SkinWidth(y,z);
        float flat=Van?.779f:Utility?.718f:Saloon?.644f:.67f;
        float turn=PI*.5f*Sat((u-flat)/(Tangent-flat));
        float f=Min(u,flat)+(1-flat)*Sin(turn);
        float back=end<0?F:E;
        float h=Sat((y-Rocker)/(Elbow(z)-Rocker));
        float relief=1-S(.333f,1.12f,u);
        float shoulder=.027f*CrownStep(h,.661f,.237f);
        float bend=(end<0?.069f:.049f)*S(.734f,1,h)+.076f*S(.302f,0,h)-.016f*CrownStep(h,.276f,.171f);
        float lip=(.066f*Min(u*u,1)+relief*(bend+shoulder));
        float retreat=radius*(1-Cos(turn))+lip*Cos(turn);
        if(u>=Tangent)return Side((int)side,z-end*(u-Tangent)*width,y,lift);
        return V(side*(width*f+lift*Sin(turn)),y,back-end*retreat+end*Cos(turn)*lift);
    }

    float Root(float z)
    {
        float dist=Min(Abs(z-A),Abs(z-B));
        if(dist>=ArchR+ArchGap)return Rocker;
        float radius=ArchR*ArchR-dist*dist;
        return radius>0?R+Sqrt(radius):Lerp(R,Rocker,S(ArchR,ArchR+ArchGap,dist));
    }
    // Outside sample rows are common to the side surface and both end caps.
    void Light()
    {
        var stations=new List<float>{Edge(-1),Edge(1),0,Cowl};
        int n=close?33:far?7:14;
        for(int i=1;i<n;i++)stations.Add(Lerp(Edge(-1),Edge(1),i/(float)n));
        if(Tailgate<Edge(1))stations.Add(Tailgate);
        foreach(float z in new[]{A,B})WheelLip(stations,z);
        stations.Sort();
        for(int i=stations.Count-1;i>0;i--)
            if(Abs(stations[i]-stations[i-1])<.0005f)stations.RemoveAt(i);

        float[] cuts=close?[0,.04f,.099f,.147f,.22f,.254f,.29f,.387f,.481f,.573f,.637f,.694f,.748f,.785f,.809f,
            .835f,.849f,.875f,.909f,.937f,.959f,.981f,1]:far?[0,.207f,.712f,.878f,1]:[0,.104f,.176f,.264f,.448f,.696f,.795f,.853f,.924f,.962f,1];
        float[] bands=far?[0,.49f,.704f,.912f,1.061f,Tangent]:
             close?[0,.112f,.211f,.302f,.407f,.51f,.568f,.622f,.667f,.698f,.728f,.757f,.792f,.836f,
             .875f,.914f,.954f,1.002f,1.037f,1.082f,1.121f,1.15f,Tangent]:
             [0,.25f,.499f,.655f,.743f,.827f,.923f,1.02f,1.093f,Tangent];
        int rows=cuts.Length;
        for(int side=-1;side<=1;side+=2){
            var shell=new Surface();
            void Ring(float z,int end,float arc){
                float lo=Root(z),h=Elbow(z);
                float y0=Rocker;
                for(int j=0;j<rows;j++){
                    // Intersect a fixed crease grid with each moving wheel-arch
                    // boundary. Unlike re-scaling, this preserves horizontal highlights.
                    float y=Max(lo+(h-lo)*cuts[j]*.077f,Lerp(y0,h,cuts[j]));
                    if(j==0)y=lo;
                    Vector3 p=end==0?Side(side,z,y):Face(end,side*arc,y);
                    var aim=end==0?X*side:new Vector3(side*S(.57f,Tangent,arc),0,end*S(Tangent,.58f,arc));
                    uint paint=White;
                    int a=shell.Vert(p,aim,new(p.X+p.Z,y),paint);
                    if(a>=rows&&j>0)shell.SmartGrid(a-rows-1,a-rows,a,a-1);
                }
            }
            for(int i=0;i<bands.Length-1;i++)Ring(Edge(-1),-1,bands[i]);
            foreach(float z in stations)Ring(z,0,0);
            for(int i=bands.Length-2;i>=0;i--)Ring(Edge(1),1,bands[i]);
            shell.SmoothNormals();
            for(int j=0;j<shell.Count;j++){
                var p=shell.Points[j];
                var norm=shell.Normals[j];
                if(Abs(p.X)<.001f){
                    norm.X=0;
                    norm=norm.Normalized();
                }
                float top=Elbow(Math.Clamp(p.Z,Edge(-1),Edge(1)))-p.Y;
                float mix=.846f*S(.063f,-.006f,top);
                if(top<.067f)norm=norm.Lerp(Y,mix).Normalized();
                shell.Normals[j]=norm;
            }
            Paint.Append(shell,Transform3D.Identity,Colors.White);
        }
        foreach(int end in new[]{-1,1})Hood(end,bands,stations);
        Trim.Box(V(0,Rocker+.059f,(E+F)*.5f),V((W-.253f)*2,.143f,E-F-.458f),0x212324);
        Rubber(A,W-R*.419f);Rubber(B,W-R*.419f);
        Greenhouse();
        Masks();
        if(Constable)Patrol();
    }
}
