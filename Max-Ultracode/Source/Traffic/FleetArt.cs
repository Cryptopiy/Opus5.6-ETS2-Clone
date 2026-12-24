using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;
public enum Vehicle { Estate,Compact,Utility,Saloon,Panel,Reefer,Longhaul,Freight, Police,DamageCar,DamageVan, Box,Aft, ColdChain,Frozen }

/// <summary>Local origin is the centre of the wheelbase on the ground, except for a semi
/// where both meshes are relative to the kingpin. Lengths are physical, in metres.</summary>
public readonly record struct Motor(float Width,float Height,float Front,float End,float AxleA,float AxleB,float Radius)
{
    public float Length=>End-Front;
    public float Waist=>Height switch{>2=>1.276f,>1.63f=>1.082f,_=>.947f};
}
public static class Fleet
{
    public static readonly Vehicle[] Moving=[Vehicle.Estate,Vehicle.Compact,Vehicle.Utility,Vehicle.Saloon,Vehicle.Panel,Vehicle.Reefer,Vehicle.Longhaul,Vehicle.Freight,Vehicle.ColdChain];
    public static Motor Size(Vehicle k)=>k switch{
        Vehicle.Estate or Vehicle.Police=>new(1.862f,1.492f,-2.346f,2.411f,-1.401f,1.401f,.332f),
        Vehicle.Compact or Vehicle.DamageCar=>new(1.783f,1.474f,-2.137f,1.989f,-1.283f,1.283f,.314f),
        Vehicle.Utility=>new(1.938f,1.738f,-2.349f,2.23f,-1.389f,1.389f,.371f),
        Vehicle.Saloon=>new(1.922f,1.446f,-2.399f,2.536f,-1.466f,1.466f,.339f),
        Vehicle.Panel or Vehicle.DamageVan=>new(2.044f,2.637f,-2.82f,3.184f,-2.023f,2.023f,.363f),
        Vehicle.Reefer=>new(2.446f,3.635f,-3.577f,4.914f,-2.251f,2.251f,.437f),
        Vehicle.Box or Vehicle.Frozen=>new(2.539f,3.968f,-1.433f,12.148f,7.672f,10.302f,.49f),
        Vehicle.Aft=>new(2.458f,3.919f,-1.121f,11.15f,7.027f,9.657f,.49f),
        _=>new(2.487f,3.779f,-4.934f,1.474f,-3.488f,.263f,.516f)
    };
    public static bool Long(Vehicle kind)=>kind is Vehicle.Longhaul or Vehicle.Freight or Vehicle.ColdChain;
    public static bool Trailing(Vehicle kind)=>kind is Vehicle.Box or Vehicle.Aft or Vehicle.Frozen;
    public static Vehicle Rear(Vehicle kind)=>kind==Vehicle.Freight?Vehicle.Aft:kind==Vehicle.ColdChain?Vehicle.Frozen:Vehicle.Box;
    public static float Tail(Vehicle kind)=>Long(kind)?Size(Rear(kind)).End:Size(kind).End;
    public static float WheelBase(Vehicle kind)=>Size(kind).AxleB-Size(kind).AxleA;
    public static bool Large(Vehicle k)=>Long(k)||k==Vehicle.Reefer;
    public static readonly uint[] CarPaint=[0xe4e5e1,0x444c57,0x18202b,0x93a2a3,0x70333b,0x365450,0x224569,0x423e37,0x314866,0xdedddb,0xcacccd,0x181b1e,0x353942,0x252731,0xb45035,0x515e6b];
    public static readonly uint[] LorryPaint=[0xefe9dc,0x234a70,0x718c9c,0x852d28,0xdb862a,0xd8d8d1,0xdddfd8,0x434d52,0x667658,0x99433c];
    public static uint Colour(Vehicle kind,int seed)
    {
        if(kind==Vehicle.Police)return 0xbfc4c6;
        if(kind==Vehicle.DamageCar)return 0xafb6b7;
        if(kind==Vehicle.DamageVan)return 0x64313c;
        if(kind==Vehicle.ColdChain)return Hash(seed*31)<.25f?0xc2cbceu:0xf2eee6u;
        if(kind==Vehicle.Panel&&Hash(seed*17)>.32f)return 0xe6e5e0;
        var list=Large(kind)||kind==Vehicle.Panel?LorryPaint:CarPaint;
        return list[(int)(Hash(seed)*list.Length)];
    }
}

public sealed partial class MotorWorks
{
    readonly Vehicle kind;
    readonly Motor spec;
    readonly bool close, far;
    readonly Model pieces=new();
    const uint Dark=0x1b1f24, Tyre=0x222326, Satin=0xa9aeb1, Window=0x273340, Inset=0x101215;
    Surface Paint=>pieces["paint"];Surface Shell=>pieces["shell"];Surface Trim=>pieces["trim"];
    Surface Alloy=>pieces["alloy"];Surface Glazing=>pieces[close||(!far&&Fleet.Large(kind))?"panes":"glazing"];
    Surface Lamp=>pieces["lamp"];Surface Pilot=>pieces["pilot"];Surface Tail=>pieces["tail"];Surface Amber=>pieces["amber"];
    Surface Gasket=>pieces["gasket"];
    float A=>spec.AxleA;
    float B=>spec.AxleB;
    float F=>spec.Front;
    float H=>spec.Height;
    float E=>spec.End;
    float W=>spec.Width*.5f;
    float R=>spec.Radius;
    public MotorWorks(Vehicle k,int level)
    {
        kind=k;spec=Fleet.Size(k);close=level==0;far=level>=2;
    }
    public Model Form()
    {
        if(Fleet.Trailing(kind))Semitrailer();
        else if(Fleet.Large(kind))Heavy();
        else {Light();Sculpt();}
        if(kind is Vehicle.DamageCar or Vehicle.DamageVan)Dent();
        if(!far){
            VehicleArt.ShadowPatch(pieces["fleetAO"],V(0,.044f,(F+E)*.5f),spec.Width*1.35f,E-F+.63f,.78f);
            if(close)foreach(float z in new[]{A,B})for(int i=-1;i<=1;i+=2){
                var patch=pieces["fleetAO"];
                int first=patch.Count;
                float shift=Fleet.Trailing(kind)?.195f:Fleet.Large(kind)?.161f:R*.419f;
                float height=R>.39f?.031f:.026f;
                VehicleArt.ShadowPatch(patch,V(i*(W-shift),height,z),R*1.534f,R*2.199f,.97f);
                for(int j=first;j<patch.Count;j++)patch.Data[j]=new(i,z>A?1:0);
            }
        }
        Model combined=new();
        foreach(var (name,src) in pieces.Parts){
            if(name is "panes" or "fleetAO" or "glare"){
                combined.Parts[name]=src;continue;
            }
            int style=name switch{"trim"=>0,"paint"=>1,"shell"=>2,"alloy"=>3,"glazing"=>4,"gasket"=>5,"lamp"=>6,"tail"=>7,"amber"=>8,"plate"=>9,"badge"=>10,"pilot"=>11,"canvas"=>12,"box"=>13,"loading"=>15,"outline"=>16,"mesh"=>17,"warm"=>18,"lens"=>19,"rotor" or "head"=>-1,_=>0};
            float unit=kind switch{Vehicle.Box=>2,Vehicle.Aft=>3,Vehicle.Frozen=>4,Vehicle.Police=>5,Vehicle.Panel or Vehicle.DamageVan=>6,_=>Fleet.Large(kind)?1:0};
            if(name=="consignment"){style=10;unit+=10;}
            if(style>=0)for(int i=0;i<src.Count;i++)src.Data[i]=new Vector2(style,unit);
            combined["motor"].Append(src,Transform3D.Identity,Colors.White);
        }
        return combined;
    }
    void Dent()
    {
        bool nose=kind==Vehicle.DamageCar;
        foreach(var (_,s) in pieces.Parts)for(int i=0;i<s.Count;i++){
            var p=s.Points[i];
            float amount=nose?S(F+1.23f,F,p.Z):S(E-1.153f,E,p.Z);
            amount*=nose?S(-1.351f,.56f,p.X):S(1.271f,-.161f,p.X);
            amount*=S(R*.73f,R*1.789f,p.Y)*S(1.681f,.817f,p.Y);
            float ridge=Sin(23.62f*p.Z+p.X*1.73f)*Sin(13.13f*p.X);
            p.Z+=(nose?1:-1)*amount*((nose?.612f:.371f)+ridge*.067f);
            p.Y+=amount*(.145f*Sin((p.Z+p.X*.063f)*7.2f)+ridge*.06f);
            p.X-=amount*(.061f+.054f*ridge)*(nose?1:-1);
            s.Points[i]=p;
            if(amount>.25f)s.Tints[i]=s.Tints[i].Lerp(C(0x302d28),.41f*amount);
        }
    }
    void Plate(Vector3 at,int face,float scale=1)
    {
        if(far){
            Shell.Rect(at+Z*(face*.012f),X*(face*.517f*scale),-Y*(.109f*scale),0x999993,Z*face);
            return;
        }
        Trim.Box(at,V(.549f,.143f,.019f)*scale,Dark);
        pieces["plate"].Rect(at+Z*(face*.0114f),X*(face*.526f*scale),-Y*(.112f*scale),White,Z*face);
    }
    void Transfer(int id,Vector3 pos,Vector3 right,Vector3 up,uint color=White)
    {
        if(far&&id!=30)return;
        pieces["badge"].Rect(pos,right,-up,color,right.Cross(up),.249f,.124f,new(id%4*.25f+.0005f,id/4*.125f+.0005f));
    }
    void Rubber(float z,float lateral,bool driven=false)
    {
        if(R>.391f&&close){ FreightAxle(z,lateral,driven);return; }
        if(close){ PassengerAxle(z,lateral);return; }
        float thick=R*(R>.39f?.585f:.653f);float rim=R*(R>.39f?.553f:.648f);
        int n=far?10:close?40:19;
        for(int i=-1;i<=1;i+=2){
            Vector3 axis=X*i;
            Vector3 c=V(i*lateral,R,z);
            var wheel=pieces["rotor"];
            int begin=wheel.Count;
            float b=thick*.5f;
            if(far){
                wheel.Rod(c-axis*b,c+axis*b,R,Tyre,n,false);
                wheel.Disk(c+axis*b,axis,R,Tyre,n,rim);
            }else{
                wheel.Lathe(c,axis,[(-b*.88f,rim),(-b,R*.84f),(-b*.862f,R*.969f),(-b*.677f,R),(b*.711f,R),(b*.937f,R*.965f),(b*1.01f,R*.872f),(b,rim*.991f)],Tyre,n);
                wheel.Disk(c-axis*(b*.87f),-axis,rim,Dark,n);
                if(close)wheel.Lathe(c,axis,[(b,R*.813f),(b*1.03f,R*.847f),(b,R*.869f)],0x272729,26);
                if(driven)wheel.Rod(c-axis*(b*2.83f),c-axis*(b*1.056f),R*.972f,Tyre,n);
            }
            int lip=wheel.Count;
            if(far)wheel.Disk(c+axis*b,axis,rim,0x82858b,n);
            else {
                wheel.Disk(c+axis*(b*.36f),axis,rim,0x282829,n);
                wheel.Lathe(c,axis,[(.061f*b,rim*.951f),(.955f*b,rim*.928f),(b,rim*.99f),(.939f*b,rim*1.034f)],0xb1b1ad,n);
                var center=c+axis*(b*.74f);
                if(R>.39f||kind is Vehicle.Panel or Vehicle.DamageVan){
                    wheel.Lathe(c,axis,[(b*.43f,rim*.93f),(b*.558f,rim*.724f),(.75f*b,rim*.55f)],Satin,n);
                    wheel.Rod(center-axis*b*.31f,center+axis*(b*.35f),rim*.54f,0x969797,n);
                    if(close)for(int j=0;j<10;j++){
                        var outwards=RY(PI*(i+1)*.5f)*RX(Tau*j/10);
                        var v=c+axis*(b*.619f)+outwards.Y*(rim*.741f);
                        wheel.Disk(v,axis,rim*.127f,0x1e2022,7);
                        wheel.Rod(v-axis*.021f-outwards.Y*(rim*.35f),v+axis*b*.55f-outwards.Y*(rim*.35f),rim*.061f,0x939493,6);
                    }
                }else {
                    if(close){
                        wheel.Disk(c+axis*(b*.482f),axis,rim*.814f,0x6a6865,n);
                        wheel.Box(c+axis*b*.561f+Z*rim*.584f,V(.061f,rim*.83f,rim*.24f),kind==Vehicle.Utility?0x883331u:0x57534cu);
                    }
                    int count=kind==Vehicle.Estate||kind==Vehicle.Police?5:kind==Vehicle.Saloon?10:kind==Vehicle.Utility?6:7;
                    for(int j=0;j<count;j++){
                        var rot=RX((Tau*j/count)+i*.09f);
                        Vector3 a=center+axis*b*.064f+rot.Y*rim*.227f;
                        Vector3 d=center+axis*b*.207f+rot.Y*rim*.95f;
                        var offset=rot.Z*rim*(count<=6?.263f:.14f);
                        var clr=kind==Vehicle.Saloon?0x65696cu:0xa7abadu;
                        if(close){
                            wheel.Beam(a,d+offset*.48f,.029f,.023f,clr,axis);
                            if(count<8)wheel.Beam(a+rot.Y*rim*.111f,d-offset*.523f,.02f,.025f,clr,axis);
                            wheel.Beam(a+axis*.012f,d+offset*.48f+axis*.013f,.024f,.006f,0xc0c0ba,axis);
                        }else wheel.Quad(a-rot.Z*.022f,a+rot.Z*.022f,d+rot.Z*.026f,d-rot.Z*.026f,clr,axis);
                    }
                    wheel.Rod(center-axis*.019f,center+axis*.028f,rim*.288f,0x838486,n);
                    if(close){
                        wheel.Disk(center+axis*.029f,axis,rim*.173f,0x313236,16);
                        for(int j=0;j<5;j++)wheel.Disk(center+axis*.03f+RX(j*Tau/5).Y*rim*.226f,axis,rim*.042f,0x242527,6);
                        wheel.Torus(c+axis*b,axis,rim*.986f,.0063f,0xcecec7,36,5);
                    }
                }
            }
            for(int j=begin;j<wheel.Count;j++)wheel.Data[j]=new Vector2((j<lip?25f:23f)+R,z);
            if(!far)Gasket.Rod(c-axis*b*1.54f,c-axis*b*.62f,R*.927f,Dark,n);
        }
    }
}
