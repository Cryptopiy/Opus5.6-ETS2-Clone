using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Shipping
{
    const float LandingStation=14194;
    const float MooringGap=7.087f;
    Node3D launch,scanner;
    Transform3D centreline;
    readonly System.Collections.Generic.List<(Node3D line,Vector3 cleat,Vector3 eye)> ties=new();
    static Vector3 LandingEdge(Route road,float s,float gap=0,float height=0)
        =>road.Sample(s).P(Quay(s)+gap,height);

    static Transform3D Alongside(Route road)
    {
        var bow=LandingEdge(road,LandingStation-10);
        var stern=LandingEdge(road,LandingStation+10);
        var frame=Frame(Flat(bow-stern).Normalized(),Y);
        var mid=Flat(LandingEdge(road,LandingStation))-frame.X*MooringGap;
        return new Transform3D(frame,mid);
    }

    void Jetty()
    {
        centreline=Alongside(route);
        var m=new Model();var inset=new Model();
        StationHull(m,inset);
        Wheelhouse(m,inset);
        AnchorWinch(m,inset);
        launch=Node(root,m.Bake(mats,"BRIS"),"Bris",2243);
        launch.Transform=centreline;
        Node(launch,inset.Bake(mats,"Trunk"),"Fittings",288);
        Model aerial=new();
        aerial["counter"].Round(Y*.16f,V(2.694f,.246f,.243f),.057f,0xe3e1d4,2);
        aerial["comb"].Box(V(0,.153f,-.128f),V(2.37f,.137f,.044f),0x46657c);
        aerial["lead"].Rod(-Y*.24f,Y*.192f,.135f,0x44443e,9);
        scanner=Node(launch,aerial.Bake(mats),"Radar",411);
        scanner.Position=RadarBase;
        // A unit hawser along local +Z, all three strands meet the same cleat.
        // Its basis aligns and stretches with the actual eye position on deck.
        var warp=new Model();
        const int steps=48;
        Vector3 Strand(float u,float phase){
            var a=Tau*u*7+phase;
            return V(.019f*Cos(a),-u*(1-u)*1.028f+.019f*Sin(a),u);
        }
        for(int i=0;i<3;i++){
            Vector3[] path=new Vector3[steps+1];
            for(int j=0;j<=steps;j++)path[j]=Strand((float)j/steps,i*Tau/3f);
            warp["counter"].Tube(path,.022f,i==0?0xcfbe94u:0xbbaf8cu,6);
        }
        var rope=warp.Bake(mats,"Hawser");
        var dock=new Model();
        for(int d=-1;d<=1;d+=2){
            var s=LandingStation+d*16;
            var point=LandingEdge(route,s,-.19f,.443f);
            var fairlead=d<0?V(3.68f,5.114f,-14.079f):V(4.642f,2.813f,14.36f);
            var bit=point;
            for(int j=-1;j<=1;j+=2){
                var run=Node(root,rope,"Spring",291);
                ties.Add((run,bit+route.Sample(s).F*(j*.127f)+Y*(j*.042f),fairlead+Vector3.Back*(j*.084f)));
            }
            // The cap and core are part of the continuous quay. Add a base, eye
            // and several working turns around the standard bollard at this pier.
            var stock=dock["crane_yellow"];var plate=dock["iron"];
            stock.Round(point-Y*.287f,V(.864f,.149f,.873f),.047f,Safety,2,route.Sample(s).Basis);
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                var bolt=point+V(i*.291f,-.191f,j*.291f);
                plate.Rod(bolt-Y*.061f,bolt+Y*.037f,.047f,0x514735,6);
            }
            stock.Rod(point+Y*.143f,point+Y*.391f,.248f,Safety,19,true,.326f);
            stock.Round(point+Y*.378f,V(1.038f,.239f,.548f),.093f,Safety,3,route.Sample(s).Basis);
            for(int n=-1;n<=1;n++)
                dock["counter"].Torus(point+Y*(.083f*n),Y,.226f,.042f,0xbaa98c,21,6);
        }
        dock.Put(root,mats,"Bitts").VisibilityRangeEnd=286;
        TowMotion(0,LandingStation);
    }

    void TowMotion(float t,float s)
    {
        if(Abs(s-LandingStation)>2341){launch.Visible=false;return;}
        launch.Visible=true;
        var swing=Rot(.00417f*Sin(t*.69f),.00282f*Cos(t*.153f),.01149f*Sin(t*.897f));
        var origin=centreline.Origin+Y*(.071f*Sin(t*.927f)+.041f*Cos(t*.443f));
        var pose=new Transform3D(centreline.Basis*swing,origin);
        launch.Transform=pose;
        scanner.Rotation=Y*(t*2.83f);
        foreach(var (line,a,local) in ties){
            var z=pose*local-a;
            var x=Y.Cross(z).Normalized();var y=z.Cross(x).Normalized();
            line.Transform=new Transform3D(new Basis(x,y,z),a);
        }
    }
}
