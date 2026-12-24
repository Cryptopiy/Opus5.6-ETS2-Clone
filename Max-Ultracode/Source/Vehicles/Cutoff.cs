using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    const float ReflectorFov=23.812f;
    const float BeamPitch=.0694f;
    ImageTexture dipped,open;
    static ImageTexture Filament(bool main)
    {
        const int n=256;
        var pixels=new byte[n*n*4];
        float f=Tan(ReflectorFov*Deg);
        static float Gauss(float v)=>Exp(-v*v);
        for(int i=0;i<n;i++)
            for(int j=0;j<n;j++){
                float h=((j+.5f)*2/n-1)*f;
                float y=(1-(i+.5f)*2/n)*f-BeamPitch;
                // European right-hand traffic. The shield raises the kerb side of the beam.
                float kink=S(-.012f,.167f,h);
                float rise=-.0126f+.0351f*kink;
                float cut=1-S(rise-.0085f,rise+.0074f,y);
                float halo=Gauss((y+.034f)*6.21f)*Gauss(h*3.06f);
                float elbow=Gauss((y+.042f-.026f*kink)*16.84f)*Gauss((h-.015f)*5.99f);
                float verge=Gauss((y+.0831f)*10.13f)*Gauss((h-.078f)*2.87f);
                float near=Gauss((y+.19f)*5.18f)*Gauss(h*2.694f);
                float high=Gauss((y+.018f)*8.64f)*Gauss(h*6.82f);
                float field=.027f+.157f*halo+cut*(.392f*elbow+.37f*verge+.291f*near);
                if(main)field=.43f*field+.53f*high+.119f*halo;
                float iridescence=Gauss((y-rise)*163f)*.0196f;
                var c=new Color(field-iridescence,field,field+iridescence).LinearToSrgb();
                int at=(i*n+j)*4;
                pixels[at]=(byte)Math.Clamp(c.R*255+.5f,0,255);
                pixels[at+1]=(byte)Math.Clamp(c.G*255+.5f,0,255);
                pixels[at+2]=(byte)Math.Clamp(c.B*255+.5f,0,255);
                pixels[at+3]=255;
            }
        using var img=Image.CreateFromData(n,n,false,Image.Format.Rgba8,pixels);
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }
    void Beams(TruckSpec t)
    {
        dipped??=Filament(false);
        open??=Filament(true);
        var type=Trim.Tractor;
        for(int i=0;i<2;i++){
            // Keep the pivot on the suspended body, just clear of the protective grille.
            var lamp=new SpotLight3D{
                Name="Beam"+i,SpotAngle=ReflectorFov,SpotAngleAttenuation=1.236f,SpotRange=84,
                SpotAttenuation=1.126f,LightColor=C(type==Tractor.Brannar?0xffe6c6u:type==Tractor.Veldra?0xfff1deu:0xfff8efu),
                LightEnergy=25,LightSpecular=.281f,LightVolumetricFogEnergy=.079f,
                Position=V(i==0?-.92f:.92f,.776f,-t.Tip-.228f),
                Basis=RY(i==0?.019f:-.043f)*RX(-BeamPitch),
                ShadowEnabled=true,ShadowBias=.08f,ShadowNormalBias=.716f,ShadowBlur=1.181f,
                ShadowOpacity=.914f,ShadowCasterMask=1|64|1024|Boulder,LightProjector=dipped,Visible=false
            };
            headlights[i]=lamp;Bulkhead.AddChild(lamp);
        }
        beamState=-1;
    }
    int beamState=-1;
    void SwitchBeams(bool enabled,bool high,int quality)
    {
        if(Remains?.Active==true){
            // Each lamp of a wreck has its own fate.
            for(int i=0;i<2;i++){
                float on=enabled?Remains.Lamp(i):0;headlights[i].Visible=on>.02f;
                headlights[i].LightEnergy=(high?(Trim.RoofLamps?42.9f:35.47f):21.72f)*(quality>=1?1:.451f)*on;
            }
            beamState=-1;return;
        }
        bool projection=quality>=1;
        int next=(enabled?1:0)+(high?2:0)+(projection?4:0);
        if(beamState==next)return;
        beamState=next;
        foreach(var lamp in headlights){
            lamp.Visible=enabled;
            lamp.ShadowEnabled=projection;
            lamp.LightProjector=projection?(high?open:dipped):null;
            float intensity=high?(Trim.RoofLamps?42.9f:35.47f):21.72f;
            lamp.LightEnergy=intensity*(projection?1:.451f);
            lamp.SpotAngle=projection?ReflectorFov:high?19.1f:16.92f;
            lamp.SpotRange=high?137:84;
        }
    }
}
