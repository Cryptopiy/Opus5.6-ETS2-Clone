using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    static void ReturnSpring(Model m,Vector3 c,Basis b,int i)
    {
        var n=X*i;var iron=m["exposed"];var polished=m["chrome"];var frame=m["shipyard"];
        var dark=m["enclosure"];
        // Moving eye above the axle, stationary spring saddle and a coil on its shank.
        var lower=c-n*.473f-Y*.037f+Z*.047f;
        var upper=c-n*.467f+b.Y*.996f+b.Z*.062f;
        var rod=(upper-lower).Normalized();
        var side=rod.Cross(X).Normalized();
        frame.Round(upper+n*.078f,V(.156f,.121f,.147f),.021f,Hauler,3,b);
        iron.Rod(upper-n*.057f,upper+n*.089f,.047f,0x645f55,16);
        Rivet(m,upper-n*.057f,-n,.021f);
        frame.Round(lower+n*.001f-Y*.016f-Z*.127f,V(.168f,.122f,.26f),.017f,Hauler,2);
        iron.Rod(lower-n*.071f,lower+n*.172f,.076f,0x696051,17);
        Rivet(m,lower-n*.071f,-n,.032f,0x74675b);
        PolishedRod(lower,upper,.023f);
        var foot=lower+rod*.124f;
        var top=lower+rod*.728f;
        var cap=top+rod*.133f;
        dark.Rod(top,cap,.039f,0x272825,19);
        iron.Rod(foot-rod*.027f,foot,.074f,0x877b69,19);
        iron.Rod(top,top+rod*.036f,.077f,0x847968,19);
        iron.Lathe(cap,rod,[(-.013f,.04f),(0,.049f),(.014f,.049f),(.022f,.04f),(.026f,.032f),(.044f,.032f),
            (.045f,.022f)],0x80766b,17);
        Vector3[] turns=new Vector3[12*19+1];
        for(int k=0;k<turns.Length;k++){
            float u=(float)k/(turns.Length-1),phase=Tau*12*u;
            turns[k]=foot.Lerp(top,u)+.061f*(n*Cos(phase)+side*Sin(phase));
        }
        iron.Tube(turns,.016f,0x797264,8,true);
        void PolishedRod(Vector3 a,Vector3 end,float r)=>polished.Rod(a,end,r,0x858074,15);
    }
    static void LiftingRam(Model m,Vector3 c,Basis b,int i)
    {
        var rubber=m["enclosure"];var iron=m["exposed"];var steel=m["shipyard"];
        var n=X*i;
        // Ram on the outboard upright with flexible feed lines and collars.
        var toe=c+n*.436f-Y*.054f-Z*.36f;
        var top=c+n*.436f+b.Y*1.829f-b.Z*.056f;
        var axis=(top-toe).Normalized();
        var cross=axis.Cross(n).Normalized();
        steel.Round(toe-n*.024f+Z*.061f,V(.128f,.121f,.203f),.014f,Hauler,2);
        var nose=toe+axis*1.137f;
        rubber.Lathe(toe,axis,[(0,.044f),(.036f,.059f),(.088f,.063f),(.13f,.051f),
            (.939f,.051f),(.951f,.058f),(1.084f,.058f),(1.109f,.062f),(1.135f,.055f),
            (1.141f,.032f)],0x333333,22);
        m["inox"].Rod(nose,top,.031f,0xb5b6b3,21);
        iron.Lathe(top,-axis,[(.023f,.038f),(.091f,.035f),(.11f,.039f),(.123f,.039f),(.126f,.029f)],0x89857a,17);
        for(int k=0;k<2;k++){
            var bearing=k==0?toe:top;
            var port=toe+axis*(k==0?.147f:.889f);
            steel.Round(bearing-n*.073f,V(.137f,.079f,.115f),.014f,Hauler,2,b);
            iron.Rod(bearing-n*.073f,bearing+n*.061f,.048f,0x605e53,15);
            Rivet(m,bearing+n*.061f,n,.021f);
            iron.Rod(port-axis*.013f,port+axis*.013f,.055f,0x595950,19);
            iron.Rod(port-cross*.037f,port-cross*.08f,.013f,0x837560,6);
            var elbow=port-cross*.08f;
            var end=toe-Z*(k==0?.177f:.237f)-Y*.081f-n*.133f;
            rubber.Tube([elbow,elbow-axis*.041f,elbow-axis*.085f-Z*.023f,
                elbow.Lerp(end,.35f)-Z*.084f,elbow.Lerp(end,.75f)-Z*.071f,end-Z*.066f+Y*.036f,
                end-Z*.038f,end],.009f,0x242526,9);
            iron.Rod(elbow,elbow-axis*.034f,.015f,0x988264,7);
            iron.Rod(end,end-Z*.033f,.015f,0x64645b,7);
        }
        // Secondary safety line with threaded jaw terminals and swaged ferrules.
        var hook=c+b.Y*1.061f+n*.279f-b.Z*.153f;
        var fixing=c-Z*1.019f+n*.277f+Y*.081f;
        var wire=(hook-fixing).Normalized();
        var across=X.Cross(wire).Normalized();
        steel.Round(fixing-Y*.042f,V(.136f,.09f,.12f),.014f,Hauler,2);
        steel.Round(hook+Z*.038f,V(.061f,.11f,.146f),.008f,Hauler,2);
        foreach(int s in new[]{-1,1}){
            var joint=s<0?fixing:hook;
            var line=-s*wire;
            iron.Rod(joint-n*.054f,joint+n*.054f,.034f,0x867c6a,11);
            Rivet(m,joint+n*.054f,n,.014f);
            for(int j=-1;j<=1;j+=2){
                var tip=joint+n*(.037f*j);
                iron.Beam(tip,tip+line*.071f,.043f,.016f,0x898374,n);
                iron.Beam(tip+line*.065f,joint+line*.107f,.037f,.014f,0x8e816b,n);
            }
            iron.Rod(joint+line*.088f,joint+line*.189f,.021f,0x767061,7);
            iron.Rod(joint+line*.142f,joint+line*.194f,.023f,0x959385,10);
        }
        var a=fixing+wire*.158f;var endWire=hook-wire*.163f;
        iron.Rod(a,endWire,.009f,0x625e55,11);
        for(int k=0;k<3;k++){
            var path=new Vector3[105];
            for(int j=0;j<path.Length;j++){
                float u=(float)j/(path.Length-1);
                float t=Tau*(17*u+k/3f);
                path[j]=a.Lerp(endWire,u)+(n*Cos(t)+across*Sin(t))*.0073f;
            }
            m["alloy"].Tube(path,.0029f,0x92908a,4);
        }
    }
}
