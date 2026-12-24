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
    float RoofWide=>W-(Van?.143f:Utility?.224f:Compact?.234f:Saloon?.29f:.251f);
    float RoofStart(float v)=>Lerp(Cowl+.027f,WindTop,v)-Sin(PI*v)*(Van?.042f:.066f);
    float RoofEnd(float v)=>Lerp(Tailgate,BootTop,v)+Sin(PI*v)*(Van?.044f:.038f);
    float TopLine(float t)=>H-(Van?.091f:.083f)
        -(Van?.029f:Compact?.091f:Saloon?.077f:.062f)*Pow(Abs(2*t-1),2.72f);
    float FrontPost=>Van?.285f:Compact?.476f:Saloon?.519f:.424f;
    float BackPost=>Van?.63f:Compact?.824f:Saloon?.873f:.739f;
    float PaneLower=>Van?.048f:.053f;
    float PaneUpper=>Van?.744f:Compact?.899f:.917f;

    // The upper belt follows the sill in plan. A pillar intersects the roof
    // almost vertically even when the windscreen has a strong rake.
    Vector3 SidePane(int i,float u,float v)
    {
        float a=RoofStart(0),b=RoofEnd(0);
        float lo=Lerp(a,b,u);
        float pillar=FrontPost;
        float zB0=Lerp(a,b,pillar),zB=zB0+(Van?.024f:.101f)*v;
        float front=RoofStart(v),rear=RoofEnd(v);
        float z=u<pillar?Lerp(front,zB,u/pillar):Lerp(zB,rear,(u-pillar)/(1-pillar));
        float r=(z-front)/(rear-front);
        float low=Elbow(lo)-.028f;
        float high=TopLine(r);
        float baseX=SkinWidth(Elbow(lo),lo)-.009f;
        float width=Lerp(baseX,RoofWide,v)+Sin(v*PI)*(Van?.041f:.027f);
        float rearTaper=Saloon?.034f:Compact?.017f:Van?.044f:.024f;
        width-=S(.794f,1,r)*rearTaper*v+.026f*S(.211f,0,r)*v;
        if(!Van)width-=.009f*S(.974f,1,v);
        return V(width*i,Lerp(low,high,v),z);
    }

    Vector3 Screen(int end,float u,float v)
    {
        var p=SidePane(1,end<0?0:1,v);
        float peak=Van?.048f:.068f;
        float y=p.Y+(1-u*u)*Lerp(.082f,peak,v)+.021f*Sin(PI*v)*(1-u*u);
        float z=p.Z+end*(1-u*u)*(Van?.1f:Saloon?.222f:.179f)*(1.014f-v*.616f);
        float bow=Van&&end>0?.019f:.032f;
        return V(p.X*u,y,z+end*bow*Sin(PI*v)*(1-u*u));
    }
    Vector3 CrownAt(float t,float u)
    {
        var lo=Screen(-1,u,1);var hi=Screen(1,u,1);
        Vector3 p=lo.Lerp(hi,t);
        float height=Lerp(Van?.048f:.068f,Van?.072f:.083f,S(.5f,0,Abs(t-.5f)));
        p.Y=TopLine(t)+(1-u*u)*height;
        float split=(Lerp(RoofStart(0),RoofEnd(0),FrontPost)+(Van?.024f:.101f)-RoofStart(1))/(RoofEnd(1)-RoofStart(1));
        float across=t<split?Lerp(0,FrontPost,t/split):Lerp(FrontPost,1,(t-split)/(1-split));
        p.X=SidePane(1,across,1).X*u;
        return p;
    }

    void Greenhouse()
    {
        // Use the glass coordinates for both the metal lip and the rubber
        // seal. Normals are sampled either side of the press, including at a seam.
        void Blank(Surface mesh,Func<float,float,Vector3> at,Vector3 aim,float a,float v,float b,float w,uint tone){
            int first=mesh.Count;
            void Corner(float u,float t){
                float p=.0011f;
                Vector3 x=at(u+p,t)-at(u-p,t),y=at(u,t+p)-at(u,t-p);
                Vector3 normal=x.Cross(y).Normalized();
                if(normal.Dot(aim)<0)normal=-normal;
                mesh.Vert(at(u,t),normal,new(u,1-t),tone);
            }
            Corner(a,v);Corner(b,v);Corner(b,w);Corner(a,w);
            mesh.SmartGrid(first,first+1,first+2,first+3);
        }
        int n=far?6:close?23:11;
        foreach(int end in new[]{-1,1}){
            float sill=end<0?Van?.161f:.144f:Van?.28f:.161f;
            float upper=Van?.718f:.936f;
            List<float> across=[-1,-.971f,-.932f,.932f,.971f,1];
            for(int j=1;j<n;j++)across.Add(Lerp(-.932f,.932f,j/(float)n));
            across.Sort();
            float[] rows=close?[0,sill-.022f,sill,.252f,.366f,.571f,.697f,upper,upper+.021f,.993f,1]:
                [0,sill-.022f,sill,.533f,upper,upper+.022f,1];
            Array.Sort(rows);
            Vector3 at(float u,float v)=>Screen(end,u,v);
            for(int j=1;j<rows.Length;j++)for(int k=1;k<across.Count;k++){
                float a=across[k-1],b=across[k],v=rows[j-1],e=rows[j];
                float edge=Max(Abs(a),Abs(b));
                bool opaque=Van&&end>0||v<sill-.0225f||e>upper+.0225f||edge>.971f;
                bool frame=!opaque&&(edge>.9345f||v<sill||e>upper);
                var mesh=opaque?Paint:frame?Gasket:Glazing;
                uint tone=opaque?White:frame?Inset:close?(end<0?0x384950u:0x26373eu):Window;
                Blank(mesh,at,Z*end,a,v,b,e,tone);
            }
            if(far||Van&&end>0)continue;
            var trim=new List<Vector3>();
            for(int z=0;z<=n;z++)trim.Add(Screen(end,z*2f/n-1,sill)+Z*(end*.005f));
            Gasket.Tube(trim.ToArray(),.011f,Dark,5);
            if(close&&end<0){
                for(int sign=-1;sign<=1;sign+=2){
                    var swept=new List<Vector3>();
                    float l=sign<0?-.878f:.043f,r=sign<0?-.05f:.857f;
                    for(int j=0;j<=12;j++){
                        float f=j/12f;
                        swept.Add(Screen(end,Lerp(l,r,f),sill+.063f-.009f*f)-Z*.026f);
                    }
                    var pivot=Screen(end,r-.085f,sill+.013f)-Z*.027f;
                    var knuckle=swept[7]-Z*.011f;
                    Trim.Rod(swept[9],pivot,.012f,0x15191a,7);
                    Trim.Beam(pivot,knuckle,.016f,.018f,Dark,Y);
                    Gasket.Tube(swept.ToArray(),.008f,Dark,6);
                    Trim.Rod(pivot+Z*.038f,pivot-Z*.009f,.019f,0x181a1c,8);
                }
            }
        }
        for(int j=0;j<n;j++)for(int i=0;i<n;i++)
            Blank(Paint,CrownAt,Y,i/(float)n,j*2f/n-1,(i+1f)/n,(j+1)*2f/n-1,White);
        float b0=FrontPost,c0=BackPost;
        float[] xcol=far?[0,.048f,b0-.026f,b0+.031f,c0,.87f,.933f,1]:
            [0,.025f,.043f,.088f,.211f,b0-.034f,b0-.021f,b0+.024f,(b0+c0)*.5f,c0,c0+.021f,.895f,.922f,.943f,.971f,1];
        Array.Sort(xcol);
        float sillV=PaneLower,topV=PaneUpper;
        float[] yrow=far?[0,sillV,.479f,topV,1]:[0,sillV-.025f,sillV,.156f,.311f,.454f,.592f,.709f,topV,topV+.025f,.972f,1];
        foreach(int side in new[]{-1,1}){
            Vector3 at(float u,float v)=>SidePane(side,u,v);
            for(int i=1;i<xcol.Length;i++)for(int j=1;j<yrow.Length;j++){
                float u=xcol[i-1],v=yrow[j-1],t=xcol[i],r=yrow[j];
                float mid=(u+t)*.5f;
                bool corner=(Saloon||Compact)&&mid>c0+.038f&&v>.591f;
                bool solid=Van&&t>b0+.025f||v<sillV-.026f||r>topV+.026f||t<=.025f||t>.94f||corner;
                bool strip=!solid&&(mid<.044f||v<sillV||r>topV||Abs(mid-b0)<.021f||mid>.919f||mid>c0&&mid<c0+.021f||i==2&&j==3);
                var sheet=solid?Paint:strip?Gasket:Glazing;
                uint color=solid?White:strip?Dark:close?u>b0?0x1c2830u:0x38474cu:u>b0?0x162127u:0x263239u;
                Blank(sheet,at,X*side,u,v,t,r,color);
            }
            if(far)continue;
            var sill=new List<Vector3>();var gutter=new List<Vector3>();var rail=new List<Vector3>();
            for(int j=0;j<=n;j++){
                float u=j/(float)n;
                float t=Van?u*(b0+.019f):Lerp(.026f,.926f,u);
                sill.Add(SidePane(side,t,sillV)+X*(side*.004f));
                gutter.Add(SidePane(side,t,topV)+X*(side*.004f));
                if(Estate||Utility)rail.Add(CrownAt(.079f+.831f*u,.829f*side)+Y*(.023f+.017f*Sin(PI*u)));
            }
            var bead=Van||Compact?Gasket:Alloy;
            uint edge=Van||Compact?0x25282au:0xaeb4b6u;
            bead.Tube(sill.ToArray(),.008f,edge,5);
            if(close)bead.Tube(gutter.ToArray(),.007f,edge,5);
            if(rail.Count>1){
                Gasket.Tube(rail.ToArray(),.022f,0x353639,6);
                for(int j=0;j<rail.Count;j+=Math.Max(1,n/2)){
                    var leg=rail[j];Trim.Rod(leg-Y*.044f,leg,.033f,Dark,6);
                }
                if(close)Alloy.Tube(rail.ConvertAll(v=>v+Y*.014f).ToArray(),.013f,Satin,6);
            }
            Doors(side,b0,c0);
        }
        if(!Van&&!Saloon&&!far)RoofLip(n);
        if(!far)CabSeats();
        if(close){
            var top=CrownAt(.812f,.013f);
            if(Van||Compact)Gasket.Rod(top,top+V(0,.154f,.239f),.009f,Dark,6,true,.004f);
            Gasket.Ellipsoid(top,V(.031f,.033f,.081f),Dark,8,4);
        }
    }

    void RoofLip(int n)
    {
        var shell=new Surface();
        for(int j=0;j<=n;j++){
            float u=-1+2*j/(float)n;
            var c=Screen(1,u,1);
            var p=c+V(0,.019f-.021f*u*u,.041f);
            var q=p+V(0,-.013f,.129f-.029f*u*u);
            int k=shell.Vert(c-Z*.057f+Y*.006f,Y,new(u,0),White);
            shell.Vert(p,Y,new(u,.4f),White);
            shell.Vert(q,Y,new(u,1),White);
            if(j==0)continue;
            shell.SmartGrid(k-3,k-2,k+1,k);
            shell.SmartGrid(k-2,k-1,k+2,k+1);
            var a=shell.Points[k-1];
            Trim.Quad(a,q,q-Y*.038f,a-Y*.038f,0x202428,Z);
            Trim.Quad(a-Y*.038f,q-Y*.038f,c-Y*.036f,shell.Points[k-3]-Y*.039f,0x1d2123,-Y);
            if(Abs(u)<.417f)Tail.Beam(a-Y*.017f+Z*.003f,q-Y*.016f+Z*.003f,.009f,.019f,0xae181c,Y);
        }
        shell.SmoothNormals();
        Paint.Append(shell,Transform3D.Identity,Colors.White);
    }
}
