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
    void Patrol()
    {
        foreach(int i in new[]{-1,1}){
            // Titles are printed on short, shaped strips so the cream negative
            // space shows the actual panel and its shoulder behind each letter.
            if(!far){
                var badge=pieces["badge"];
                const int n=12;
                for(int j=0;j<n;j++){
                    float a=j/(float)n,b=(j+1f)/n;
                    Vector3 Leg(float s,float t){
                        float z=-.426f-(s-.5f)*.739f*i;
                        return Side(i,z,.622f+.024f*z+.177f*(.5f-t),.018f);
                    }
                    badge.Quad(Leg(a,0),Leg(b,0),Leg(b,1),Leg(a,1),White,X*i,.249f/n,.124f,new(.5005f+.249f*a,.5005f));
                }
            }
            var stem=V(.436f*i,H+.036f,-.072f);
            Trim.Round(stem,V(.092f,.172f,.197f),.019f,Dark,Fillet);
            if(!far)Gasket.Round(stem-Y*.052f,V(.263f,.065f,.216f),.03f,0x252729,Fillet);
            if(close){
                var mount=V(i*.286f,.589f,-2.401f);
                Gasket.Round(mount,V(.139f,.064f,.059f),.013f,0x181b1e,2);
                MountFlash(mount-Z*.028f,-Z,0x1f4984);
                mount=V(.463f*i,.832f,2.406f);
                Gasket.Round(mount,V(.135f,.046f,.059f),.014f,0x1f2526,2);
                MountFlash(mount+Z*.03f,Z,0x234789);
            }
        }
        var top=V(0,H+.124f,-.072f);
        Trim.Round(top,V(1.158f,.062f,.304f),.03f,0x141619,2);
        pieces["lens"].Round(top+Y*.064f,V(1.122f,.092f,.283f),.043f,0x175eae,3);
        Trim.Round(top+Y*.118f,V(1.131f,.027f,.284f),.013f,0x32383d,Fillet);
        Transfer(18,top+Y*.064f+Z*.147f,X*.573f,Y*.099f);
    }

    void MountFlash(Vector3 p,Vector3 direction,uint tint)
    {
        for(int i=-2;i<=2;i++)
            pieces["lens"].Rod(p+X*(.021f*i),p+X*(.021f*i)+direction*.011f,.0095f,tint,7);
    }
}
