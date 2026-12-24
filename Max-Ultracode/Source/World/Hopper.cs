using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

public static partial class Town
{
    // The bin, vertical bucket elevator and maintenance deck are separate
    // prototypes to allow anything from one cell to a three-cell battery.
    internal static void HarvestKit(Materials mats,Instances items)
    {
        foreach(string key in new[]{"binSkin","flashing","oxidized"}){
            var m=mats.Custom(key,"sheet",true);
            m.SetShaderParameter("steel",mats.Tex("metal.jpg"));
            m.SetShaderParameter("grain",mats.Tex("metal_nr.png"));
            m.SetShaderParameter("flecks",mats.Tex("noise.png"));
            m.SetShaderParameter("plated",key!="binSkin");
            m.SetShaderParameter("red",key=="oxidized");
        }
        void Add(string id,Action<Model,Model> create){
            var kit=new Model();var trim=new Model();create(kit,trim);
            items.Add("farm"+id,kit,1463);
            items.Add("fix"+id,trim,312);
        }
        Add("Silo",Hopper);
        Add("Elevator",Elevator);
        Add("Bridge",Gallery);
        Add("Equipment",Bays);
        Add("Barn",Ricks);
        Add("Korn",Implement);
        Add("Gatter",Gate);
    }

    const uint Spangle=0xb3b6b5,Bleached=0xc4c6bf, Mill=0x5d6162, DarkZinc=0x686b66;
    internal const float BankSpacing=10.63f;
    static Vector3 Orbit(float r,float angle,float h)=>V(r*Cos(angle),h,r*Sin(angle));

    static void Hopper(Model cross,Model trim)
    {
        var slab=cross["form"];
        var steel=cross["galva"];var leg=cross["steel"];
        var body=cross["binSkin"];var roof=cross["flashing"];
        var hardware=trim["iron"];var brace=trim["galva"];
        const float radius=4.62f,low=4.19f,high=15.16f;
        slab.Rod(Y*-.93f,Y*.15f,radius+.425f,0xcdc0af,39,true,radius+.425f,1.67f);
        cross["contact_foot"].Rect(Y*.066f,X*15.61f,Z*15.61f,White,Y);
        const int round=64;
        steel.Rod(Y*1.14f,Y*low,.588f,0x848786,round,false,radius-.07f);
        leg.Rod(Y*.828f,Y*1.33f,.549f,0x5d574b,20);
        for(int i=0;i<11;i++){
            float y=low+.99727f*i;
            uint paint=Blend(0xc5cacf,0xf3f1e7,.23f+Hash(i*912+6)*.58f);
            body.Rod(Y*y,Y*(y+.999f),radius,paint,round,false,radius,1);
            steel.Rod(Y*(y-.016f),Y*(y+.036f),radius+.025f,i==0?Mill:0x9ca09d,round,false);
            if(i%2==0){
                brace.Torus(Y*(y+.052f),Y,radius+.025f,.0123f,0xa7a699,56,4);
            }
        }
        steel.Rod(Y*(low-.255f),Y*low,radius+.051f,Spangle,round,false);
        steel.Rod(Y*high,Y*(high+.177f),radius+.047f,DarkZinc,round,false);
        roof.Rod(Y*(high+.116f),Y*17.67f,radius+.168f,0xced0cb,round,false,.744f,1);
        steel.Rod(Y*17.658f,Y*17.816f,.849f,Bleached,28);
        steel.Rod(Y*17.821f,Y*18.444f,.54f,0x828381,22);
        leg.Rod(Y*18.434f,Y*18.546f,.604f,0x565654,22);
        const int sections=16;
        for(int i=0;i<sections;i++){
            float a=Tau*i/sections;
            var fan=RY(-a);
            var bot=Orbit(radius-.217f,a,0);
            var edge=Orbit(radius+.056f,a,0);
            var head=Orbit(radius+.16f,a,high+.11f);
            steel.Beam(head,Orbit(.731f,a,17.713f),.088f,.101f,Bleached);
            steel.Box(edge+Y*9.631f,V(.091f,11.114f,.122f),i%2==0?Spangle:Bleached,fan);
            for(int j=0;j<2;j++)
            for(int k=0;k<12;k++){
                var stud=edge+Y*(4.31f+k*.948f)+fan.X*.064f+fan.Z*(j-.5f)*.184f;
                hardware.Box(stud,V(.023f,.038f,.032f),DarkZinc,fan);
            }
            if(i%2!=0)continue;
            var side=Orbit(radius-.217f,a+Tau*2/sections,0);
            leg.Box(bot+Y*2.081f,V(.222f,4.16f,.291f),0x797d80,fan);
            for(int sign=-1;sign<=1;sign+=2)
                steel.Box(bot+Y*2.17f+fan.X*(sign*.114f),V(.047f,4.066f,.349f),Spangle,fan);
            slab.Box(bot+Y*.321f,V(.6f,.462f,.747f),0xe2dfd5,fan,1);
            leg.Box(bot+Y*.583f,V(.49f,.07f,.563f),Mill,fan);
            steel.Beam(bot+Y*.645f,side+Y*3.48f,.119f,.094f,0x858985);
            steel.Beam(side+Y*.645f,bot+Y*3.48f,.119f,.101f,0x968d83);
            brace.Beam(bot+Y*3.17f,edge+Y*4.11f,.214f,.137f,Spangle);
        }
        Ladder(steel,hardware,V(0,.777f,radius+.442f),15.919f);
        for(float y=2;y<16;y+=1.87f)
            for(int i=-1;i<=1;i+=2)
                brace.Box(V(i*.303f,y,radius+.199f),V(.063f,.068f,.587f),Mill);
        hardware.Beam(V(-.35f,16.337f,radius+.447f),V(-.35f,18.677f,.15f),.056f,.092f,Spangle);
        hardware.Beam(V(.35f,16.337f,radius+.447f),V(.35f,18.677f,.15f),.056f,.092f,Spangle);
        for(float t=0;t<1;t+=.0562f){
            hardware.Box(V(0,15.423f+t*2.32f,5.01f-t*4.87f),V(.868f,.094f,.264f),0x81807a);
        }
        foreach(float z in new[]{-1.11f,1.11f}){
            steel.Beam(V(-2.08f,16.546f,z),V(-2.08f,18.523f,z*.42f),.148f,.136f,Spangle);
            steel.Beam(V(2.08f,16.546f,z),V(2.08f,18.523f,z*.42f),.148f,.136f,Spangle);
        }
    }

    static void Ladder(Surface body,Surface trim,Vector3 start,float height)
    {
        for(int i=-1;i<=1;i+=2)
            body.Box(start+Y*height*.5f+X*(i*.314f),V(.063f,height,.069f),Spangle);
        for(float v=.152f;v<height-.63f;v+=.312f)
            trim.Rod(start+Y*v-X*.318f,start+Y*v+X*.318f,.024f,Mill,6,false);
        for(float v=2.24f;v<height;v+=1.417f){
            var old=start+V(.485f,v,.069f);
            for(int j=1;j<=9;j++){
                var pt=start+Orbit(.485f,j*PI/9,v)+Z*.069f;
                trim.Beam(old,pt,.035f,.055f,DarkZinc);
                if(j%2==0)trim.Beam(pt,pt+Y*Min(height-v,1.42f),.033f,.027f,Mill);
                old=pt;
            }
        }
    }

    static void Gallery(Model frame,Model trim)
    {
        const float span=BankSpacing;
        var web=frame["galva"];var pipe=frame["steel"];
        var rail=trim["iron"];
        var centre=Y*18.635f;
        web.Box(centre,V(span,.193f,1.317f),0x8c8d85);
        pipe.Rod(centre-X*span*.5f+Z*.313f+Y*.446f,centre+X*span*.5f+Z*.313f+Y*.446f,.155f,Spangle,10,false);
        for(int i=-1;i<=1;i+=2){
            var post=centre+Z*(.601f*i)-X*(span*.5f);
            web.Box(post+X*span*.5f-Y*.285f,V(span,.119f,.127f),Mill);
            for(int j=0;j<=9;j++){
                var foot=post+X*(span*j/9);
                web.Box(foot+Y*.545f,V(.061f,1.16f,.059f),Spangle);
                if(j<9)rail.Beam(foot,foot+X*(span/9)-Y*.33f,.081f,.073f,Mill);
                if(j%2==0)rail.Beam(foot,foot-Y*.31f,.074f,.068f,Mill);
            }
            web.Box(post+X*span*.5f+Y*1.111f,V(span,.059f,.062f),Spangle);
            rail.Box(post+X*span*.5f+Y*.631f,V(span,.046f,.04f),DarkZinc);
        }
    }

    static void Elevator(Model frame,Model trim)
    {
        // The feed tower sits exactly one bridge span past the last silo.
        var concrete=frame["floor"];var iron=frame["galva"];var belt=frame["steel"];
        var rivet=trim["iron"];var flash=trim["galva"];
        concrete.Box(Y*-.255f,V(4.79f,.976f,5.095f),0xd6c6b3,default,1.166f);
        belt.Box(V(0,10.96f,-.21f),V(.851f,21.97f,1.19f),Mill);
        iron.Box(V(.18f,11.06f,.463f),V(.578f,21.91f,.266f),Bleached);
        for(int i=0;i<4;i++){
            var fan=RY(i*PI*.5f);
            var p=fan*V(-1.272f,0,-1.272f);var next=fan*X*2.544f;
            iron.Box(p+Y*10.51f,V(.179f,21.03f,.177f),Spangle);
            for(int j=0;j<7;j++){
                var baseA=p+Y*(j*2.98f+.22f);
                var a=(j%2==0?baseA+next:baseA);
                var b=(j%2==0?baseA:baseA+next)+Y*2.976f;
                iron.Beam(baseA,baseA+next,.13f,.181f,Mill);
                iron.Beam(a,b,.129f,.124f,DarkZinc);
                flash.Beam(a.Lerp(b,.419f),b,.077f,.182f,Spangle);
            }
            var landing=p+Y*21.039f;
            iron.Beam(landing,landing+next,.16f,.15f,Spangle);
            rivet.Beam(landing,landing+Y*1.14f,.058f,.059f,DarkZinc);
            rivet.Beam(landing+Y*1.14f,landing+Y*1.14f+next,.058f,.059f,DarkZinc);
        }
        foreach(float height in new[]{4.297f,11.713f,18.64f,21.043f}){
            belt.Box(Y*height,V(3.296f,.196f,3.396f),DarkZinc);
            foreach(int sign in new[]{-1,1}){
                flash.Box(V(sign*1.497f,height+.531f,1.432f),V(.071f,1.116f,.071f),Mill);
                flash.Box(V(sign*1.497f,height+1.061f,0),V(.071f,.058f,3.28f),Mill);
                flash.Box(V(sign*1.497f,height+.613f,0),V(.054f,.042f,3.28f),Mill);
            }
        }
        iron.Box(Y*21.893f,V(1.82f,1.748f,1.923f),Bleached);
        belt.Box(Y*22.793f,V(2.069f,.166f,2.104f),Mill);
        var motor=V(.467f,22.07f,1.19f);
        belt.Rod(motor-X*.723f,motor+X*.434f,.31f,0x597474,11);
        for(int i=0;i<9;i++)
            rivet.Rod(motor-X*(.139f+.072f*i),motor-X*(.091f+.072f*i),.337f,0x305155,12);
        // Spout to the collection trailer.
        Vector3 u=V(.423f,14.18f,.316f),outlet=V(.423f,5.52f,10.54f);
        iron.Rod(u,outlet,.327f,0xb7bbb4,13);
        iron.Rod(outlet+Y*.184f,outlet-Y*.688f,.351f,0x777975,12);
        for(int j=0;j<8;j++){
            var pt=outlet-Y*(.412f+.132f*j);
            flash.Rod(pt,pt-Y*.134f,.385f,0x56514a,13,false,.297f);
        }
        for(int i=0;i<=7;i++){
            var a=u.Lerp(outlet,i*.125f);
            belt.Rod(a,a+(outlet-u).Normalized()*.115f,.37f,Mill,9,false);
        }
        for(int i=-1;i<=1;i+=2){
            iron.Rod(V(i*1.28f,18.97f,.866f),u.Lerp(outlet,.852f),.032f,DarkZinc,5,false);
            rivet.Rod(V(i*.19f,20.87f,1.19f),u.Lerp(outlet,.827f),.017f,0x303131,5,false);
        }
        Ladder(iron,rivet,V(-.433f,.699f,1.693f),20.793f);
    }
}
