using Godot;
using System;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

// The side roads, hedges, crop boundaries, orchard rows and cut streambed
// use the same metre grid. Doubles as a deterministic map for sector jobs.
public static partial class Linden
{
    const int Origin=23000,Width=5632,Data=Width*2048*2;
    static byte[] book;
    static readonly Reach[] Spans=new Reach[2801];
    public static void Read()
    {
        if(book!=null)return;
        var sheet=Godot.FileAccess.GetFileAsBytes("res://Textures/linden.dat");
        if(sheet.Length!=Data+Width*8+44816)throw new InvalidOperationException("Steinbach");
        for(int i=0;i<Spans.Length;i++){
            int p=Data+Width*8+i*16;
            Spans[i]=new(BitConverter.ToSingle(sheet,p),BitConverter.ToSingle(sheet,p+4),
                        BitConverter.ToSingle(sheet,p+8),BitConverter.ToSingle(sheet,p+12));
        }
        book=sheet;
    }
    public static ImageTexture Coverage()
    {
        Read();
        using var img=Image.CreateFromData(Width,2048,false,Image.Format.Rg8,book.AsSpan(0,Data).ToArray());
        return ImageTexture.CreateFromImage(img);
    }
    static int Index(float s,float d)=>((int)(s-Origin)+(int)(d+1024)*Width)*2;
    public static int Field(float s,float d)
        =>s<23586||s>=27970||Abs(d)>=1024 ? 0 : book[Index(s,d)];
    public static float Edge(float s,float d)
        =>s<23586||s>=27970||Abs(d)>=1024 ? 0 : book[Index(s,d)+1]*.25f;
    public static float Lane(float s,int side)
    {
        float t=Math.Clamp(s-Origin-.5f,0f,Width-1.001f);
        int i=(int)t;
        int a=Data+4*(i+(side>0?Width:0));
        return Lerp(BitConverter.ToSingle(book,a),BitConverter.ToSingle(book,a+4),t-i);
    }
    public readonly record struct Reach(float Offset,float Cosine,float Surface,float Radius)
    {
        public float Along(float d)=>(d-Offset)*Cosine;
        public float Depth(float d)=>Radius-Abs(Along(d));
        public float At(float delta)=>Offset+delta/Cosine;
    }
    public static Reach Creek(float s)
    {
        float t=Math.Clamp((s-24600)*2,0,2799.9998f);
        int i=(int)t;
        float a=t-i;
        var l=Spans[i];var r=Spans[i+1];
        return new(Lerp(l.Offset,r.Offset,a),Lerp(l.Cosine,r.Cosine,a),Lerp(l.Surface,r.Surface,a),Lerp(l.Radius,r.Radius,a));
    }

    public static void Meadow(float s,float d,int side,float away,float urban,float baseY,float big,float med,float small,ref float y,ref float forest,ref float dry,ref float crop)
    {
        float edit=Band(s,23822,27664,228);
        float divide=edit*S(1107,800,d);
        float wild=Band(s,27071,27280,67)*S(275,137,d);
        if(away>.47f&&divide>.0001f){
            // A series of gentle folds, with a shallower trough under the village.
            float near=Sat(Band(s,24742,25744,156)+Band(s,26576,26955,131));
            float support=S(3,14,away)*(1-urban*S(42,19,away)*(side<0||s>25640?1:0));
            float field=Min(away,589);
            float run=(big-.529f)*.187f+(med-.51f)*.072f;
            float drift=Fold(s*.00479f,side);
            float ripples=Fold(.00922f*s+.01411f*d,side)*.037f+
                         Sin(s*.02291f-.0334f*d+.79f*side)*.0085f;
            float lip=Min(field,132)*(drift*.044f+.143f*(med-.49f)+ripples);
            float billow=field*(.058f+.006f*drift+run)+lip;
            billow+=S(45,451,d)*(17.67f*Sin(.00587f*s+.00442f*d+.44f*side)+36.5f*(big-.42f));
            billow+=Min(field,321)*.033f*Sin(.00879f*s-.0187f*d-1.79f*side);
            billow+=Min(14,field)*.116f*(small-.431f);
            float level=side>0?-.021f:.015f;
            float face=side>0?Lerp(.061f,-.018f,S(26160,26550,s)):.061f;
            float rural=Lerp(level*field+lip*.51f,billow,S(36,293,d));
            float ridge=Min(field,95)*(side>0?-.0199f:.027f)+Max(0,field-95)*(face+.051f*Sin(s*.00462f));
            ridge+=S(48,221,d)*((med-.5f)*9.12f+.69f*lip+6.84f*Sin(.00941f*s+.0236f*d+side));
            ridge=Lerp(ridge,billow,S(228,608,d));
            float finish=Lerp(rural,ridge,near);
            float mix=S(220,740,d)*.34f+(1-edit)*.22f;
            float ground=baseY+finish-.226f;
            ground=Lerp(ground,Max(8,y),mix);
            y=Lerp(y,Max(4.72f,ground),divide*support*(1-wild));
            float valley=side>0?Band(s,24710,25862,122):0;
            if(valley>0){
                float foot=Lerp(.014f,.043f,S(25600,24800,s));
                float shoulder=baseY-.17f-Min(33,away)*.031f+Max(0,away-33)*foot;
                shoulder+=S(10,78,away)*(1.57f*Sin(.0295f*s-.031f*away)+.585f*(small-.516f));
                y=Lerp(y,shoulder,valley*S(280,54,d)*support*.913f);
            }
            int kind=Field(s,side*d);
            float clear=kind==0?0:1;
            if(kind==0)forest=Max(forest,edit*S(265,588,d)*(.484f+.41f*med));
            float stand=kind==11?.22f:kind==12?.03f:.014f;
            forest=Lerp(forest,stand,clear);
            dry=Lerp(dry,kind==2?.774f:kind==7?.72f:kind==12?.116f:.29f+med*.32f,clear*.75f);
            crop=kind==2?1:0;
        }
        if(side>0&&s>=24600&&s<=26000&&away>1.3f){
            var brook=Creek(s);
            float edge=-brook.Depth(d);
            if(edge>76)return;
            float outer=Band(s,24673,25952,47);
            // Upstream the natural bank lies well above the road. Ease it in
            // over the verge so that the hedge is not buried in a near-vertical cut.
            float high=S(13,25,edge)*urban;
            float gap=S(1.33f+high*.916f,3.98f+high*7.206f,away);
            float longSlope=BankIncline(s);
            float roll=S(-.38f,2.4f,edge);
            float bed=brook.Surface-.79f-.64f*S(-.86f,-3.69f,edge)+.69f*(small-.41f);
            float channel=brook.Surface+.812f+Max(0,edge)*longSlope+.55f*(small-.45f);
            float verge=Lerp(bed,channel,roll);
            float breadth=S(58,12,edge)*outer*gap;
            float close=S(12,5,edge)*outer*gap;
            y=Lerp(y,verge,breadth);
            forest*=1-close;
            crop*=1-close;
            dry*=1-.88f*close;
        }
    }

    static float BankIncline(float s)=>.073f+.074f*(1-Band(s,25145,25580,160));
    static float Fold(float phase,int side)=>Sin(phase+2.31f*side);
}
