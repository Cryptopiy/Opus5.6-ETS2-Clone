using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;

namespace Kammweg;

public sealed partial class Streaming
{
    void SurveyFarms()
    {
        var table=new float[8192*2*4];
        foreach(var lot in Arable.Farms){
            int dir=Sign(lot.Side);
            var centre=Land.Sample(lot.S,lot.Side).Position;
            var dif=Flat(Land.Sample(lot.S+9,lot.Side).Position-Land.Sample(lot.S-9,lot.Side).Position);
            float scale=Math.Clamp(dif.Length()/18,.789f,1.116f);
            var axis=dif.Normalized()*(-dir/scale);
            for(int j=-101;j<101;j++){
                int i=(lot.S-15872+j+(dir>0?8192:0))*4;
                table[i]=centre.X;table[i+1]=centre.Z;
                table[i+2]=axis.X;table[i+3]=axis.Z;
            }
        }
        byte[] raw=new byte[table.Length*4];
        Buffer.BlockCopy(table,0,raw,0,raw.Length);
        using var img=Image.CreateFromData(8192,2,false,Image.Format.Rgbaf,raw);
        mats.ShaderMat("earth").SetShaderParameter("farm_tex",ImageTexture.CreateFromImage(img));
    }
    void Granaries(Piece p)
    {
        if(p.First<16200||p.First>=23400)return;
        foreach(var lot in Arable.Farms){
            if(!p.Contains(lot.S))continue;
            int side=Sign(lot.Side);
            var q=route.Sample(lot.S);
            var pad=Plot(p,lot.S,Abs(lot.Side)-q.Half,side).Position;
            var dif=Flat(Land.Sample(lot.S+9,lot.Side).Position-Land.Sample(lot.S-9,lot.Side).Position);
            var along=dif.Normalized()*-side;
            var frame=new Basis(along,Y,along.Cross(Y));
            float scale=Math.Clamp(dif.Length()/18,.789f,1.116f);
            Growers(p,pad,frame,lot,scale);
        }
    }

    static void Growers(Piece p,Vector3 pad,Basis b,Arable.Yard lot,float scale)
    {
        int arrangement=lot.Plan;
        int n=arrangement switch {0=>3,1=>2,2=>0,_=>1};
        var r=new Dice(lot.S*1373);
        float flip=arrangement is 0 or 3?1:-1;
        var group=p.Group;
        // The road-space survey fans out near the outside of a bend. Use a
        // uniform transform for buildings so cylindrical bins remain circular.
        var basis=b*Basis.FromScale(Vector3.One*scale);
        Vector3 Pos(float x,float z,float y=0)=>pad+basis*V(x,y,z);
        var frontage=p.Built["contact_foot"];
        void Structure(string name,float x,float z,float theta=0,float size=1,float y=0,uint tint=0xffffff){
            var origin=Pos(x,z,y);
            var rot=basis*RY(theta)*Basis.FromScale(Vector3.One*size);
            group.Place("farm"+name,origin,rot,tint);
            group.Place("fix"+name,origin,rot);
        }
        void House(float x,float z,float theta,int house){
            var hb=basis*RY(theta);
            var plan=Town.Plans[house];
            var centre=Pos(x,z,-.052f);
            var front=centre+hb.Z*(plan.Length*.5f);
            group.Place("cottage"+house,front,hb,Blend(0xe4ddca,0xfffffa,r.Next()));
            group.Place("woodwork"+house,front,hb);
            if(r.Coin(.65f))group.Place("chimneys",front+hb*Town.Chimney(plan,1));
            frontage.Rect(centre+.184f*Y,hb.X*26.71f,hb.Z*22.08f,White,Y);
            group.Place("timber",front+hb*V(-3.55f,.08f,.93f),hb);
            group.Place("roadster",front+hb*V(-1.54f,.161f,1.727f),hb*RY(-.26f));
            group.Place("planter",front+hb*V(2.94f,.312f,.61f),hb);
            group.Place("geranium",front+hb*V(2.94f,.468f,.61f),hb);
            for(int j=0;j<20;j++){
                float d=(j-9.5f)*.743f;
                if(d>-.96f&&d<1.553f)continue;
                var blossom=front+hb*V(d,.017f,3.664f+r.Range(-.079f,.19f));
                var style=hb*Basis.FromScale(V(1.47f,r.Range(.77f,1.07f),1.415f));
                group.Place("boxwood",blossom,style);
                if(j%2==0)group.Place(j%4==0?"daisy":"rose",blossom+hb.Z*.37f,style);
            }
            group.Place("ivy",front+hb*V(plan.Breadth*.5f-.661f,.076f,.16f),hb*Basis.FromScale(V(1.914f,plan.Eave*.84f,.613f)));
        }
        if(n>0){
            float lead=flip>0?-36.27f:36.03f;
            float depth=arrangement==0?-17.2f:-15.68f;
            float k=arrangement==0?1:arrangement==1?.856f:.92f;
            float length=Town.BankSpacing*k;
            for(int i=0;i<n;i++){
                Structure("Silo",lead+flip*i*length,depth,0,k,-.01f,Blend(0xe7dcd4,0xffffff,r.Next()));
                Structure("Bridge",lead+flip*(i+.5f)*length,depth,0,k);
            }
            float tower=lead+flip*n*length;
            Structure("Elevator",tower,depth,0,k);
            p.Built["form"].Box(Pos(tower,depth+6.6f,-.176f),V(5.62f*scale,.413f,13.349f*scale),0xc7b5a2,b,2.4f);
        }
        if(arrangement is 0 or 1 or 3){
            float x=flip*21.62f;
            const float z=-17.32f;
            Structure("Equipment",x,z);
            var apron=Pos(x,z+.884f);
            Structure("Korn",x+3.683f,z+3.483f,-.043f,1,.161f);
            if(arrangement==1)Structure("Korn",x+4.032f,z+.27f,.071f,1,.161f);
            for(int row=0;row<3;row++)
            for(int stack=0;stack<3;stack++)
            for(int l=0;l<3-row/2;l++)
                group.Place("squareBale",apron+basis*V(9.146f+1.94f*l+row*.36f,.15f+row*1.221f,stack*1.24f+.266f),basis*RY(-.063f+stack*.021f));
        }
        float barnX=arrangement==0?28.1f:arrangement==1?24.3f:arrangement==2?-19.3f:-6.377f;
        float barnZ=arrangement is 0 or 1?16.63f:-16.017f;
        float turn=barnZ>0?PI:0;
        if(arrangement!=0||lot.S==19159){
            Structure("Barn",barnX,barnZ,turn);
            var face=Pos(barnX,barnZ)+basis*RY(turn)*Z*6.089f;
            group.Place("ivy",face+basis.X*9.471f,basis*RY(turn)*Basis.FromScale(V(2.64f,5.758f,.51f)));
            group.Place("timber",face+basis*RY(turn)*V(-6.465f,.076f,1.09f),basis*RY(turn));
            Structure("Korn",barnX+Cos(turn)*6.41f,barnZ+Cos(turn)*8.148f,turn+.12f,1,.112f);
        }
        if(arrangement==2){
            var mid=Pos(25.8f,-16.3f,-.077f);
            group.Place("loft3",mid,basis);
            group.Place("stable3",mid,basis);
            frontage.Rect(mid+Y*.213f,basis.X*28,basis.Z*23,White,Y);
            Structure("Korn",32.1f,-8.13f,-.39f,1);
        }
        float home=arrangement==0?-28.7f:arrangement==1?-29.09f:arrangement==2?28.39f:25.48f;
        float azimuth=(home<0?1:-1)*r.Range(.243f,.437f);
        House(home,15.77f,azimuth,arrangement switch{0=>5,1=>4,2=>r.Coin(.5f)?7:6,_=>2});
        float shed=Sign(home)*-1;
        p.Stands.Add(new((lot.S%2==1)?Vehicle.Panel:Vehicle.Estate,lot.S,new(b*RY(PI*.37f),Pos(23.62f*shed,4.52f,.062f))));
        if(lot.S%3!=0)p.Stands.Add(new(Vehicle.Compact,lot.S+1,new(b*RY(PI*-.435f),Pos(home,-3.96f,.093f))));
        if(arrangement is 0 or 3){
            for(int j=0;j<3;j++)
            for(int l=0;l<5-j;l++){
                float x=(15.68f+j*.854f+l*1.769f)*shed;
                if(lot.S==19159)x-=12.32f;
                var place=Pos(x,18.384f,.087f+j*1.412f);
                group.Place("roll",place,basis);
                group.Place("chaff",place,basis);
                if(j==0)frontage.Rect(place,basis.X*3.84f,basis.Z*3.44f,White,Y);
            }
        }
        // Low growth deliberately clusters under the split rails. Keep the
        // gate and tractor turning circle exposed on the gravel.
        var garden=new Dice(lot.S*773+371);
        for(int j=0;j<3278;j++){
            float u=garden.Range(-46,46);
            float z=garden.Range(-29.5f,31.11f);
            float lateral=Abs(Abs(u)-40);
            float outer=Abs(z-26.78f);
            float gap=Abs(u*Sign(lot.Side)+.129f*z+3.1f*Sin(z*.043f));
            float hedge=Min(lateral,outer);
            if(gap<4.2f&&z>0)continue;
            if(Abs(z)<8.7f&&lateral>2.27f)continue;
            if(z<0&&Abs(u)<38.96f)continue;
            if(z>0&&z<23.77f&&Abs(u)<38.97f){
                if(Abs(u-home)<10.3f)continue;
                if(barnZ>0&&Abs(u-barnX)<11.62f&&z<23)continue;
                if(arrangement is 0 or 3&&z>15.9f&&z<20.95f&&(lot.S==19159?u>1f&&u<13.9f:u*shed>13&&u*shed<25.7f))continue;
                if(Abs(u)>10&&z<9.44f)continue;
            }
            float turf=Noise(61.72f+u*.113f,z*.238f+lot.S*.0242f);
            float bunch=Max(S(.56f,.841f,turf),S(3.64f,.234f,hedge));
            if(!garden.Coin(.281f+bunch*.693f))continue;
            float rise=garden.Range(.38f,.76f)*(.386f+.84f*bunch);
            float reach=rise*garden.Range(.93f,1.52f);
            string key=Botany.Tufts[garden.Coin(.123f)?4+garden.Pick(4):garden.Pick(4)];
            var limb=basis*RY(garden.Next()*PI)*Basis.FromScale(V(reach,rise,reach));
            group.Place(key,Pos(u,z),limb,Blend(0x9ca476,0xfffcdd,garden.Next()));
            if(lateral<1.916f&&garden.Coin(.23f))
                Blackthorn(group,garden,Pos(u,z),garden.Range(.39f,1.18f),garden.Range(1.05f,1.89f),garden.Pick(4),true);
            if(hedge<1.927f&&bunch>.55f&&garden.Coin(.394f)){
                float h=garden.Range(.535f,1.948f);
                group.Place(Botany.Grass[6],Pos(u,z,-.052f),basis*RY(garden.Next()*PI)*Basis.FromScale(V(h*1.6f,h,h*1.6f)),0xc4c882);
            }
        }
        // Split rails, curving access, the farm lane and a shelter belt.
        for(int i=0;i<17;i++){
            float x=4.62f*(i-8);
            float gate=-.129f*26*Sign(lot.Side)-3.086f*Sign(lot.Side);
            if(Abs(x-gate)<6.144f)continue;
            Structure("Gatter",x,26.8f);
            if(r.Coin(.517f))Blackthorn(group,r,Pos(x,27.771f),r.Range(.561f,.987f),1.43f,i%4,true);
        }
        for(int i=-1;i<=1;i+=2)
        for(int j=0;j<11;j++){
            float z=-24.64f+4.62f*j;
            Structure("Gatter",40*i,z,PI*.5f);
            if(j==1||j==3||j==6||j==8||j==10){
                var pos=Pos((42.761f+r.Range(0,1.76f))*i,z,-.214f);
                float rise=r.Range(15.1f,23.72f);
                if(i==Sign(home)||i==1&&arrangement==2)Lombardy(group,r,pos,rise,rise*.89f);
                else Specimen(group,4+r.Pick(3),pos,rise*.657f,rise*.76f,r.Next()*PI,Blend(0xa6ae73,0xeaf0b9,r.Next()));
            }
        }
        float border=home-Sign(home)*11.34f;
        for(int j=0;j<3;j++){
            var pos=Pos(border+r.Range(-.712f,.696f),10.51f+5.73f*j,-.23f);
            float h=r.Range(18.47f,24.721f);
            if(arrangement is 0 or 1)Lombardy(group,r,pos,h,h*.91f);
            else Specimen(group,6,pos,h*.618f,h*.644f,r.Next()*PI,0xe4deb3);
        }
    }
}
