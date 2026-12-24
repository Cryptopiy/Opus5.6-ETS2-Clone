using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // Real wall openings. A section spanning one sawtooth can be seen end-on
    // through the upper windows. Light bars, inner beams and glazing are at
    // different depths so they slide past one another while the cab moves.
    static void HighBay(Model mass,Model near,float w,float h,float depth,float low,uint white,int a,int j)
    {
        float rise=h-low,mid=(h+low)*.5f,x=w*.5f;
        var panel=mass["hallwall"];var room=mass["workroom"];var iron=mass["iron"];
        var jamb=mass["postmat"];var glass=mass["clerestory"];
        int seed=a*389+j*31;
        bool shortHall=rise<1.6f;
        float cap=shortHall?.264f:.651f,sill=shortHall?.18f:.367f,high=rise-cap-sill;
        float centre=low+sill+.5f*high;
        // Outside of the end wall and back of the last row.
        panel.Box(V(x-.079f,mid,-depth*.5f),V(.157f,rise,depth),white);
        panel.Box(V(0,mid,-depth+.079f),V(w-.11f,rise,.158f),white);
        room.Box(V(0,low+.014f,-depth*.5f),V(w-.122f,.034f,depth-.072f),0x57534a);
        room.Box(V(0,h-.031f,-depth*.5f),V(w-.121f,.058f,depth-.232f),0x998e7c);
        // Make an aperture followed by a bank of separately glazed lights.
        void Sash(Basis b,Vector3 c,float span,float gap,int n,int id)
        {
            Vector3 S(float u,float v,float z=0)=>c+b*V(u,v,z);
            var extent=span*.5f;
            float margin=.5f*(span-gap);
            for(int i=-1;i<=1;i+=2){
                panel.Box(S(i*(extent-margin*.5f),mid,-.075f),V(margin+.002f,rise,.152f),white,b);
                jamb.Box(S(i*gap*.5f,centre,.019f),V(.078f,high+.141f,.146f),0x666762,b);
            }
            panel.Box(S(0,low+.5f*sill,-.078f),V(gap+.001f,sill,.154f),white,b);
            panel.Box(S(0,h-cap*.5f,-.078f),V(gap+.001f,cap,.154f),white,b);
            int rows=shortHall?2:3;
            float by=high/rows,bx=gap/n;
            for(int r=0;r<=rows;r++){
                float y=centre+(r-rows*.5f)*by;
                bool baseRail=r==0;
                jamb.Box(S(0,y,.051f),V(gap+.123f,baseRail?.076f:r==rows?.065f:.032f,baseRail?.194f:.083f),baseRail?0x777161u:0x625e56u,b);
                if(baseRail)iron.Box(S(0,y-.041f,.138f),V(gap+.129f,.051f,.029f),0x443b32,b);
                if(r==rows)break;
                for(int l=0;l<n;l++){
                    var t=S(bx*(l+.5f)-gap*.5f,y+by*.5f,.007f);
                    uint tint=Blend(0x415955,0xccdecd,Hash(seed+id*2513+l*93+r*5));
                    glass.Rect(t,b.X*bx,-Y*by,tint,b.Z);
                }
            }
            for(int l=1;l<n;l++){
                var post=S(bx*l-gap*.5f,centre,.024f);
                bool main=l%4==0;
                jamb.Box(post,V(main?.059f:.031f,high,main?.115f:.087f),0x605e58,b);
                if(main){
                    near["iron"].Box(post-Y*high*.5f+b.Z*.109f,V(.105f,.141f,.058f),0x554539,b);
                    near["steel"].Disk(post-Y*high*.5f+b.Z*.143f,b.Z,.022f,0x939184,7);
                }
            }
        }
        if(j%3==0)
            panel.Box(V(0,mid,-.086f),V(w-.015f,rise,.172f),white);
        else Sash(Basis.Identity,Vector3.Zero,w-.014f,w*.639f,w>19?18:14,3);
        if(j==0){
            float span=depth*.25f;
            for(int k=0;k<4;k++){
                var root=V(-x,0,-span*(k+.5f));
                Sash(RY(-.5f*PI),root,span,span*.836f,depth>65?18:14,k+6);
                if(k>0&&(k!=2||a!=13674)){
                    var top=root+Z*(span*.5f)+Y*(h-.29f)-X*.284f;
                    var down=top-Y*(h-.474f);
                    jamb.Rod(down,top,.09f,0x76756c,9);
                    near["iron"].Tube([down+Y*.23f,down,down+V(-.166f,-.084f,0)],.087f,0x514d43,9,true);
                    for(int i=0;i<5;i++){
                        var collar=down+Y*(.3f+i*(h-.86f)*.25f);
                        iron.Rod(collar,collar+Y*.041f,.107f,0x47483f,9);
                        near["steel"].Box(collar+X*.104f,V(.186f,.034f,.046f),0x7d7e78);
                    }
                }
            }
            if(a==13674){
                // Lead the centre downpipe around the fire door and landing.
                float at=-.5f*depth, back=at+2.274f;
                var top=V(-x-.283f,h-.289f,at);
                var heel=V(-x-.283f,.249f,back);
                jamb.Tube([top,V(top.X,6.763f,at),V(top.X,6.671f,at+.08f),V(top.X,6.181f,back-.08f),V(top.X,6.091f,back),heel,heel+V(-.169f,-.161f,0)],.084f,0x88847b,9,true);
                for(int i=0;i<4;i++){
                    var lug=heel+Y*(.211f+i*1.751f);
                    near["iron"].Box(lug+X*.106f,V(.234f,.054f,.106f),0x6a5949);
                }
            }
            jamb.Rod(V(-x-.17f,h-.198f,0),V(-x-.17f,h-.198f,-depth),.149f,0x686967,11);
        }else panel.Box(V(-x+.079f,mid,-depth*.5f),V(.157f,rise,depth-.1f),white);
        void Truss(Basis b,Vector3 pivot,float len,int n)
        {
            float dy=shortHall?.426f:.793f;
            var lower=pivot-Y*dy;
            room.Box(pivot,V(len,.08f,.106f),0x514e44,b);
            room.Box(lower,V(len,.087f,.139f),0x595546,b);
            for(int k=0;k<n;k++){
                float st=len*((float)k/n-.5f);
                bool up=(k%2==0);
                room.Beam((up?lower:pivot)+b.X*st,(up?pivot:lower)+b.X*(st+len/n),.061f,.063f,0x48433a);
            }
        }
        void TubeLamp(Basis b,Vector3 pivot,float length,int id)
        {
            bool live=(id%11!=3 && id%7!=4);
            var top=pivot+Y*.094f;
            room.Box(top,V(length+.126f,.11f,.275f),0x685f4d,b);
            for(int i=-1;i<=1;i+=2){
                var hang=top+b.X*(.338f*length*i);
                room.Rod(hang,V(hang.X,h-.043f,hang.Z),.014f,0x555752,5);
                var strip=pivot+b.Z*(.068f*i);
                uint c=live?(id%3==2?0xffefe1u:0xffe6b6u):0x8e8879u;
                room.Box(strip,V(length,.058f,.055f),c,b);
            }
            if(live)Glare.Sprite(mass["glare"],pivot,b.Z,.453f,0xffcb7a,-14);
        }
        // Keep the first four bays near the end wall open over the trusses.
        if(j==0){
            var b=RY(-PI*.5f);
            for(int k=0;k<2;k++){
                float xx=-x+1.18f+5.33f*k;
                Truss(b,V(xx,h-.21f,-.5f*depth),depth-.43f,(int)depth);
                for(int i=0;i<8;i++){
                    var roof=V(xx+1.249f,h-.071f,-depth*(i+.524f)*.125f);
                    if((i+k)%3!=0)room.Box(roof,V(1.746f,.016f,depth*.081f),0xabaef4,b);
                    var strip=V(xx+.241f,centre+.334f*high*Hash(seed+i*31+k),roof.Z+.964f*Sin(i));
                    TubeLamp(b,strip,2.1f+.511f*Cos(i*3),seed+i+17*k);
                }
            }
        }
        if(j%3!=0){
            Truss(Basis.Identity,V(0,h-.198f,-1.408f),w-.353f,(int)w);
            for(int k=0;k<4;k++)
                TubeLamp(Basis.Identity,V(w*((k+.5f)*.176f-.352f),centre+.25f*high*Cos(k*2),-1.024f-(k%2)*2.055f),1.78f,seed+k);
        }
        if(j%3!=0||j==0){
            int n=j==0?10:1;
            for(int k=0;k<n;k++){
                float z=-(k+.551f)*depth/10f;
                Truss(Basis.Identity,V(0,h-.419f,z),w-.35f,(int)w);
                for(int side=-1;side<=1;side+=2)
                    room.Box(V(side*(x-1.88f),mid,z),V(.182f,rise,.161f),0x413f36);
            }
        }
    }
}
