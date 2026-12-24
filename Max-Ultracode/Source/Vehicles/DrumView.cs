using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    // Four overlapping frusta from the vehicle, updated in turns. The shader receives
    // the pose from the actual capture, including the relative displacement since then.
    readonly SubViewport[] facets=new SubViewport[4];
    readonly Camera3D[] views=new Camera3D[4];
    readonly Transform3D[] observed=new Transform3D[4];
    readonly string[] localToFace={"to_back","to_right","to_front","to_left"};
    ShaderMaterial steelTank;
    int oldWeather=-1,lastFacet,facetSize;
    bool hadReflection;
    float lastGain=-1;
    void NewFacets()
    {
        steelTank=mats.ShaderMat("silo");
        string[] names={"backdrop","starboard","fore","port"};
        for(int i=0;i<4;i++){
            var target=new SubViewport{Name="Drum"+i,UseHdr2D=true,Size=new(576,504),OwnWorld3D=false,
                PositionalShadowAtlasSize=0,RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled,MeshLodThreshold=3};
            root.GetParent().AddChild(target);
            var view=new Camera3D{Name="TankView"+i,Near=.378f,Far=6780,Fov=90,
                CullMask=WorldMask|Outside|Return|Stratus.Veil};
            target.AddChild(view);view.MakeCurrent();
            steelTank.SetShaderParameter(names[i],target.GetTexture());
            facets[i]=target;views[i]=view;observed[i]=Transform3D.Identity;
        }
    }

    void BarrelReflection(Camera3D camera,Atmosphere air,bool gallery,int returns)
    {
        if(Trim.Trailer!=Body.Tanker||air.Quality==0||(camera.CullMask&Load)==0){
            if(hadReflection)steelTank.SetShaderParameter(Word.Of("filmed"),0f);
            hadReflection=false;lastGain=-1;return;
        }
        var body=Cargo.GlobalTransform;
        var centre=body*V(0,2.526f,4.637f);
        float distance=centre.DistanceTo(camera.GlobalPosition);
        float gain=S(71,37,distance);
        if(steelTank==null)NewFacets();
        if(Abs(gain-lastGain)>.001f){
            steelTank.SetShaderParameter(Word.Of("filmed"),gain);
            lastGain=gain;
        }
        if(gain<=.0001f){hadReflection=false;return;}
        // From the seat the tank appears only in the wing mirrors, a few hundred pixels tall.
        bool seat=(camera.CullMask&Inside)!=0;
        if(seat&&returns==0){hadReflection=false;return;}
        int sky=(int)air.Mode*8+(int)air.Time;
        bool reset=!hadReflection||oldWeather!=sky;
        oldWeather=sky;hadReflection=true;
        uint layers=WorldMask|Outside|Return|Stratus.Veil|(gallery?Fine:0);
        int wanted=0;
        if(gallery||reset&&!seat)wanted=15;
        else if(seat){
            for(int j=0;j<2;j++)if((returns&(1<<j))!=0)
                wanted|=Facets(body,Bulkhead.GlobalTransform*V(j==0?-1.55f:1.55f,2.6f,-.8f));
        }else wanted=Facets(body,camera.GlobalPosition);
        int size=seat?320:576;
        // A resized picture holds stray memory until its first exposure, so all four are taken at once.
        if(facetSize!=size){facetSize=size;foreach(var facet in facets)facet.Size=new(size,size*7/8);wanted=15;reset=true;}
        int phase=-1,other=-1;
        bool turn=seat?Rota.Turn(4,3):gallery?Rota.Turn(3,1):Rota.Turn(air.Quality==3||air.Quality==2&&distance<17?1:air.Quality==2?2:4,1);
        // The next one that the shell can reflect towards this eye.
        if(turn&&wanted!=0){
            for(phase=(lastFacet+1)%4;(wanted&(1<<phase))==0;phase=(phase+1)%4){}
            lastFacet=phase;
            if(air.Quality==3&&!seat)other=(phase+2)%4;
        }
        for(int i=0;i<4;i++){
            bool stale=(wanted&(1<<i))!=0&&centre.DistanceSquaredTo(observed[i].Origin)>(seat?900:121);
            if(reset&&(wanted&(1<<i))!=0||stale||i==phase||i==other){
                var view=views[i];
                view.Environment=air.Optic;
                view.CullMask=layers;
                view.Far=seat?1600:6780;
                var dir=body.Basis*(i==0?Z:i==1?X:i==2?-Z:-X);
                observed[i]=new(M.Frame(dir,body.Basis.Y),centre);
                view.GlobalTransform=observed[i];
                facets[i].RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
            }
            steelTank.SetShaderParameter(Word.Of(localToFace[i]),observed[i].AffineInverse()*body);
        }
    }
    // Which of the four pictures the eye finds in the shell. Rows of points along the barrel, its
    // flanks, shoulders and both heads, each with the direction that its surface throws back.
    static int Facets(Transform3D body,Vector3 eye)
    {
        var p=body.AffineInverse()*eye;
        int seen=0;
        void Look(Vector3 at,Vector3 n)
        {
            var v=(at-p).Normalized();
            float facing=v.Dot(n);
            if(facing>-.03f)return;
            var r=v-n*(2*facing);
            float x=Abs(r.X),z=Abs(r.Z);
            if(z>x*.86f)seen|=r.Z>0?1:4;
            if(x>z*.86f)seen|=r.X>0?2:8;
        }
        for(int k=0;k<5;k++){
            float z=.6f+k*2.6f;
            for(int side=-1;side<=1;side+=2){
                Look(V(side*1.2f,2.5f,z),V(side,0,0));
                Look(V(side*.85f,3.3f,z),V(side*.72f,.69f,0));
                Look(V(side*.9f,1.75f,z),V(side*.74f,-.67f,0));
            }
            Look(V(0,3.65f,z),Y);
        }
        for(int side=-1;side<=1;side++){
            Look(V(side*.6f,2.5f,11.2f),V(side*.35f,0,.94f));
            Look(V(side*.6f,2.5f,.1f),V(side*.35f,0,-.94f));
        }
        return seen;
    }
}
