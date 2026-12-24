using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

public static partial class Town
{
    static void Bays(Model shell,Model trim)
    {
        const float span=31.8f,width=span*.5f,depth=7.68f,top=7.15f,pitch=.36f;
        const float high=top+depth*pitch;
        var post=shell["galva"];var slab=shell["form"];var lower=shell["kiln"];
        var rail=shell["steel"];var steel=trim["galva"];var fill=trim["iron"];var rubber=trim["rubber"];
        var sheet=shell["flashing"];
        shell["contact_foot"].Rect(Y*.141f,X*42.92f,Z*29.12f,White,Y);
        slab.Box(Y*-.312f,V(span+.117f,.912f,depth*2+1.12f),0xbab5a4,default,3.8f);
        const uint Green=0x718264;
        lower.Box(V(0,1.289f,-depth),V(span,2.77f,.31f),0xc19776,default,2.52f);
        sheet.Box(V(0,4.832f,-depth-.039f),V(span,4.791f,.076f),0x6a6e61,default,1);
        for(int s=-1;s<=1;s+=2){
            float x=s*width;
            lower.Box(V(x,1.261f,0),V(.297f,2.758f,depth*2),0xefcdad,default,2.52f);
            slab.Box(V(x,2.586f,0),V(.341f,.183f,depth*2+.047f),0xb4a89a,default,2.55f);
            sheet.Box(V(x,4.82f,0),V(.078f,4.731f,depth*2),Green,default,1);
            sheet.Polygon([V(x,top,depth),V(x,top,-depth),V(x,high,0)],X*s,Green,1.003f);
            for(int j=0;j<=9;j++){
                float z=(j-4.5f)*depth*2/9;
                var mid=V(x,2.66f,z);
                post.Box(mid+X*(s*.064f)+Y*((high-pitch*Abs(z)-2.653f)*.5f),
                    V(.075f,high-pitch*Abs(z)-2.62f,.117f),DarkZinc);
            }
            post.Box(V(x+s*.07f,top,0),V(.094f,.197f,depth*2+.28f),Mill);
            float slope=Atan(pitch)*s;
            var b=RX(slope);
            float dz=depth+.793f;
            float length=dz/Cos(slope);
            for(int j=0;j<21;j++){
                float side=(j-10)*1.568f;
                bool rust=Hash(171*j+93*s+100)<.492f;
                var m=shell[rust?"oxidized":"flashing"];
                var p=V(side,high+.169f-pitch*dz*.5f,s*dz*.5f);
                m.Box(p,V(1.572f,.119f,length+.035f),rust?0xb7937du:0xaca8a0u,b,1);
                steel.Box(p-b.X*.78f+b.Y*.061f,V(.063f,.052f,length+.023f),0x878078,b);
            }
            for(int j=0;j<6;j++){
                float u=(j+.75f)*depth/6;
                post.Box(V(0,high-u*pitch-.018f,u*s),V(span+.95f,.209f,.181f),0x695b46,b);
            }
            float eave=high-dz*pitch;
            post.Rod(V(-width-.433f,eave,dz*s),V(width+.433f,eave,dz*s),.125f,DarkZinc,9);
            foreach(int corner in new[]{-1,1}){
                float xx=corner*(width+.213f);
                steel.Tube([V(xx,eave,dz*s),V(xx,eave-.416f,dz*s),V(xx,eave-1.11f,depth*s),V(xx,.57f,depth*s),V(xx,.363f,(depth+.439f)*s)],.106f,0x767675,9);
            }
        }
        rail.Rod(V(-width-.639f,high+.252f,0),V(width+.639f,high+.252f,0),.179f,0x93806d,9);
        // Rolled I girders hold the roof high enough to reverse in a loaded trailer.
        for(int k=0;k<=4;k++){
            float x=(k-2)*span*.25f;
            for(int s=-1;s<=1;s+=2){
                var pos=V(x,top*.5f,(depth-.192f)*s);
                post.Box(pos,V(.126f,top,.34f),DarkZinc);
                foreach(int edge in new[]{-1,1})
                    post.Box(pos+Z*(.165f*edge),V(.221f,top,.071f),Spangle);
                slab.Box(V(x,.467f,pos.Z),V(.517f,.97f,.561f),0xd6cfc0,default,1.45f);
                var a=V(x,top,(depth-.192f)*s);
                post.Beam(a-Y*1.72f,a-Z*(s*1.873f),.141f,.157f,Mill);
                post.Beam(a,V(x,high,0),.14f,.177f,Spangle);
                for(int j=1;j<=6;j++){
                    float z=s*(6-j)*1.227f;
                    var root=V(x,top-.12f,z);
                    steel.Beam(root,root+Y*(1.096f+(j-2)*.438f),.097f,.1f,0x86867a);
                    post.Beam(root+Z*(s*1.227f),V(x,high-.115f-pitch*Abs(z),z),.131f,.123f,DarkZinc);
                }
            }
            post.Box(V(x,top-.172f,0),V(.164f,.175f,2*depth),Spangle);
        }
        for(int k=-1;k<=1;k+=2){
            post.Beam(V(-width,k==1?2.7f:top,-depth+.164f),V(-width*.5f,k==1?top:2.7f,-depth+.164f),.097f,.113f,Mill);
            fill.Box(V(k*8,6.43f,.68f),V(1.73f,.23f,.421f),0x3f4545);
            trim["room"].Box(V(k*8,6.327f,.67f),V(1.518f,.08f,.311f),0xffdfac);
        }
        slab.Box(V(-8.04f,1.32f,-2.14f),V(.244f,2.677f,9.183f),0xbabdba,default,2.28f);
        slab.Box(V(.013f,1.32f,-2.14f),V(.244f,2.677f,9.183f),0xbabdba,default,2.28f);
        // Uneven piles of threshed grain below the rear wall.
        void Heap(float offset,uint tint,float size){
            var grain=shell["gravel"];
            float Peak(float u,float v){
                float n=.66f+.48f*Noise(u*.367f,v*.328f);
                float rise=Max(0,1-Pow(Abs(u*.242f),1.41f)-Pow(Abs(v*.1717f),1.633f));
                return .092f+size*rise*n*S(3.691f,3.396f,Abs(u))*S(5.448f,4.994f,Abs(v));
            }
            for(int j=0;j<=20;j++){
                for(int i=0;i<=16;i++){
                    float u=(i-8)*.466f,v=(j-10)*.546f;
                    var pt=V(offset+u,Peak(u,v),v-1.81f);
                    var normal=V(Peak(u-.28f,v)-Peak(u+.28f,v),.56f,Peak(u,v-.28f)-Peak(u,v+.28f)).Normalized();
                    int id=grain.Vert(pt,normal,new(u*.48f,v*.465f),tint);
                    if(i*j!=0)grain.Grid(id-18,id-1,id,id-17);
                }
            }
        }
        Heap(-11.98f,0xffdba0,2.8f);Heap(-4.06f,0xffc475,3.61f);
        // A spare rear tyre and two timber pallet stacks.
        var tyre=V(-8.548f,1.126f,4.625f);
        rubber.Torus(tyre,V(1,.17f,0).Normalized(),.774f,.216f,0x242424,27,9);
        var wood=trim["planks"];
        for(int row=0;row<2;row++)
        for(int j=0;j<8-row*3;j++){
            var pallet=V(row*1.51f-14.56f,.246f+j*.225f,6.98f);
            var fan=RY(j*.018f-.09f);
            for(int l=0;l<3;l++)wood.Box(pallet+fan.X*((l-1)*.517f),V(.121f,.164f,1.09f),0x97795a,fan,1);
            for(int l=0;l<7;l++)wood.Box(pallet+Y*.101f+fan.Z*((l-3)*.153f),V(1.26f,.061f,.123f),0xd8b387,fan,1);
        }
    }

    static void Ricks(Model shell,Model trim)
    {
        const float h=6.01f,x=10.6f,z=5.81f,pitch=.736f;
        const float peak=h+z*pitch;
        var brick=shell["kiln"];var apron=shell["sandstone"];
        var tile=shell["redroof"];var post=shell["pine"];var wood=shell["siding"];
        var bar=shell["iron"];var nail=trim["iron"];var panel=trim["planks"];var lead=trim["galva"];
        shell["contact_foot"].Rect(Y*.122f,X*32.67f,Z*22.48f,White,Y);
        brick.Box(Y*(h*.5f-.135f),V(x*2,h+.27f,z*2),0xd6ac91,default,2.52f);
        apron.Box(Y*.04f,V(x*2+.136f,1.116f,z*2+.145f),0xc0ad95,default,1.79f);
        for(int s=-1;s<=1;s+=2){
            float e=s*x;
            brick.Polygon([V(e,h,z),V(e,h,-z),V(e,peak,0)],X*s,0xcca989,2.52f);
            float dz=z+.645f;
            float theta=Atan(pitch)*s;
            var frame=RX(theta);
            tile.Box(V(0,peak+.126f-pitch*dz*.5f,s*dz*.5f),V(x*2+1.238f,.21f,dz/Cos(theta)+.066f),0xc7b19c,frame,2.978f);
            post.Box(V(0,h-.204f,s*(z+.211f)),V(x*2+.96f,.232f,.363f),0x55482c,default,1.733f);
            bar.Rod(V(-x-.588f,h-.44f,s*dz),V(x+.581f,h-.44f,s*dz),.097f,Mill,8);
            for(int k=-1;k<=1;k+=2){
                post.Beam(V(x*k+k*.593f,h-.48f,s*dz),V(x*k+k*.593f,peak+.021f,0),.132f,.31f,0x947b5e,Y,1.79f);
                lead.Tube([V(k*(x-.166f),h-.476f,s*dz),V(k*(x-.166f),h-1,s*(z+.117f)),V(k*(x-.166f),.41f,s*(z+.117f)),V(k*(x-.166f),.29f,s*(z+.461f))],.086f,DarkZinc,9);
            }
            // Segmented, gently arched stone surrounds and steel mullions.
            for(int j=0;j<4;j++){
                float xx=(j<2?-1:1)*(4.64f+(j%2)*3.641f);
                var sill=V(xx,1.456f,s*(z+.111f));
                apron.Box(sill,V(1.829f,.163f,.374f),0xffead5,default,1.57f);
                bar.Box(sill+Y*.837f,V(1.617f,1.549f,.235f),0x312c29);
                shell["window"].Box(sill+Y*.837f+Z*(s*.074f),V(1.372f,1.351f,.125f),0x31383e);
                for(int l=-1;l<=1;l++){
                    nail.Box(sill+Y*.838f+X*(.326f*l)+Z*(s*.142f),V(.047f,1.433f,.054f),0x625e55);
                    nail.Box(sill+Y*(.838f+.328f*l)+Z*(s*.142f),V(1.397f,.053f,.049f),0x665d4b);
                }
                for(int t=-6;t<=6;t++){
                    float a=t*.063f;
                    brick.Box(sill+Y*(1.628f+(Cos(a)-.955f)*2.24f)+X*(2.24f*Sin(a)),V(.131f,.288f,.279f),t%3==0?0xc2a287u:0xa88264u,RZ(-a),1.35f);
                }
            }
        }
        post.Rod(V(-x-.67f,peak+.143f,0),V(x+.67f,peak+.143f,0),.174f,0x987764,11);
        const uint Bottle=0x465b42;
        var gate=V(0,2.348f,z+.104f);
        bar.Box(gate,V(5.42f,4.817f,.256f),0x242321);
        for(int sign=-1;sign<=1;sign+=2){
            var door=gate+X*(1.283f*sign);
            wood.Box(door+Z*.176f,V(2.518f,4.45f,.114f),Bottle,default,1.73f);
            for(int l=0;l<=13;l++){
                float u=(l-6.5f)*.181f;
                panel.Box(door+Z*.249f+X*u,V(.174f,4.413f,.054f),
                          Blend(0x536345,0x788269,Hash(l*367)),default,1.081f);
            }
            post.Box(gate+X*(sign*2.675f)+Z*.179f,V(.197f,4.759f,.277f),0x695342,default,1.23f);
            for(float dh=-1.67f;dh<1.78f;dh+=1.638f){
                var hinge=door+X*(.777f*sign)+Y*dh+Z*.31f;
                bar.Box(hinge,V(1.392f,.112f,.052f),0x313133);
                for(int j=0;j<4;j++){
                    var stud=hinge+X*((j-1.5f)*.34f);
                    nail.Rod(stud,stud+Z*.059f,.031f,0x706656,7);
                }
            }
        }
        post.Box(gate+Y*2.364f+Z*.186f,V(5.76f,.292f,.328f),0x826046,default,1.74f);
        lead.Tube([gate+Y*3.017f,gate+Y*3.011f+Z*.496f,gate+Y*2.871f+Z*.579f],.049f,Mill,8);
        var origin=gate+Y*2.881f+Z*.58f;
        bar.Rod(origin,origin-Y*.166f,.073f,0x384043,14,false,.31f);
        trim["room"].Disk(origin-Y*.168f,-Y,.276f,0xffcf97,14);
        var hut=V(0,h+1.411f,-z+.047f);
        panel.Box(hut,V(.399f,.544f,.416f),0x9f8465,default,1.63f);
        nail.Disk(hut-Z*.213f,-Z,.076f,0x141619,12);
        panel.Box(hut+Y*.294f,V(.516f,.062f,.624f),0x674e39,RX(-.196f),.858f);
    }

    static void Gate(Model gate,Model trim)
    {
        var plank=gate["pine"];var bar=gate["iron"];
        foreach(int sign in new[]{-1,1}){
            plank.Box(V(sign*2.31f,.49f,0),V(.17f,1.772f,.181f),0xb9a084,default,1.369f);
            trim["galva"].Box(V(sign*2.31f,1.374f,0),V(.183f,.044f,.2f),DarkZinc);
        }
        for(int j=0;j<3;j++)plank.Box(V(0,.288f+j*.421f,.057f),V(4.62f,.157f,.095f),0xb19a79,default,1.673f);
        bar.Beam(V(-2.31f,.263f,-.036f),V(2.31f,1.213f,-.036f),.071f,.086f,Mill);
        for(int side=-1;side<=1;side+=2)
            for(int j=0;j<2;j++)
            trim["iron"].Box(V((side*2.27f),.273f+j*.866f,.125f),V(.318f,.093f,.039f),0x6a5246);
    }

    static void Implement(Model kit,Model trim)
    {
        // Three-point spring-tine harrow.
        var body=kit["enamel"];var metal=kit["iron"];var stuff=trim["steel"];
        for(int i=0;i<4;i++){
            float z=(i-1.5f)*.583f;
            body.Box(V(0,.818f,z),V(4.93f,.158f,.146f),0x8a3026);
            for(int j=-6;j<=6;j++){
                var foot=V(j*.37f+(i%2)*.14f,.792f,z);
                metal.Tube([foot,foot+V(0,-.249f,.124f),foot+V(0,-.53f,.112f),foot+V(0,-.723f,-.157f)],.041f,0x36322e,5);
                stuff.Box(foot+V(0,-.661f,-.097f),V(.135f,.047f,.288f),0x544d42,RX(-.493f));
            }
        }
        foreach(int i in new[]{-1,1}){
            body.Box(V(i*2.292f,.878f,0),V(.164f,.168f,1.79f),0x702d24);
            body.Beam(V(i*1.52f,.87f,.52f),V(.11f*i,1.836f,.149f),.147f,.128f,0xb04625);
            metal.Rod(V(i*1.978f,.474f,.24f),V(i*2.314f,.474f,.24f),.16f,Mill,12);
            kit["rubber"].Torus(V(i*2.146f,.474f,.24f),X,.317f,.147f,0x262524,13,6);
        }
        metal.Box(V(0,1.826f,.164f),V(.467f,.118f,.141f),Mill);
    }
}
