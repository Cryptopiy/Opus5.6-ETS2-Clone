using Godot;
using System;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

public static partial class Arable
{
    const int Origin=15872;
    const int Data=4096*1024*2;
    static byte[] acreage;
    public static void Read()
    {
        acreage??=Godot.FileAccess.GetFileAsBytes("res://Textures/acre.dat");
        if(acreage.Length!=Data+65536+4096*1024)throw new InvalidOperationException("Vogelsberg survey");
    }
    public static ImageTexture Tracks()
    {
        Read();
        var table=new float[4*8192*2];
        for(int i=0;i<8192*2;i++){
            int side=i<8192?-1:1;
            float s=Origin+(i%8192)+.5f;
            table[i*4]=BitConverter.ToSingle(acreage,Data+i*4);
            foreach(var loop in Harvest){
                if(side!=loop.Side||s<loop.A-30||s>loop.B+30)continue;
                table[i*4+1]=s-Math.Clamp(s,loop.A,loop.B);
                table[i*4+2]=loop.Radius;
                table[i*4+3]=s-loop.A;
            }
        }
        byte[] raw=new byte[table.Length*4];Buffer.BlockCopy(table,0,raw,0,raw.Length);
        using var img=Image.CreateFromData(8192,2,false,Image.Format.Rgbaf,raw);
        return ImageTexture.CreateFromImage(img);
    }
    public static ImageTexture Coverage()
    {
        Read();
        using var img=Image.CreateFromData(4096,1024,false,Image.Format.Rg8,acreage.AsSpan(0,Data).ToArray());
        return ImageTexture.CreateFromImage(img);
    }
    static int Index(float s,float d)
    {
        int i=(int)((s-Origin)*.5f);
        int j=(int)((d+1024)*.5f);
        return (i+4096*j)*2;
    }
    public static int Crop(float s,float d)
        =>s<16060||s>=23585||Abs(d)>=1024 ? 0 : acreage[Index(s,d)];
    public static float Edge(float s,float d)
        =>s<16060||s>=23585||Abs(d)>=1024 ? 0 : acreage[Index(s,d)+1]*.25f;
    public static uint Parcel(float s,float d)=>(uint)Index(s,d)/2;
    public static float Stand(float s,float d)
        =>s<16060||s>=23585||Abs(d)>=1024 ? 0 : acreage[Data+65536+Index(s,d)/2]*(1/255f);
    public static float Lane(float s,int side)
    {
        float t=Math.Clamp(s-Origin-.5f,0f,8190.99f);
        int i=(int)t;
        int a=Data+4*(i+(side>0?8192:0));
        return Lerp(BitConverter.ToSingle(acreage,a),BitConverter.ToSingle(acreage,a+4),t-i);
    }

    // Open the roadside woodland around sweeping vistas.
    public static bool Wood(float s,float d,int side)
    {
        if(s<16110||s>23559||d>1021)return true;
        if(Crop(s,d*side)!=0)return false;
        float lane=Lane(s,side);
        if(d>lane+10)return true;
        if(d>lane-13)return false;
        float pocket=Noise(.00542f*s+side*96,21.5f+.0096f*d);
        float reveal=side==1?Band(s,16450,16871,65)+Band(s,17350,17639,63)+Band(s,20081,20419,87)
                            :Band(s,16856,17224,83)+Band(s,18000,18250,67);
        return d>21&&pocket>.414f+Sat(reveal)*.47f;
    }

    public static void Level(float s,float d,int side,float away,float baseY,float big,float med,float small,ref float y,ref float trees,ref float dry)
    {
        if(s<16060||s>=23585||d<14||d>1154)return;
        float sideRoad=Lane(s,side);
        float strength=Band(s,16230,23460,122)*S(1140,804,d);
        float open=strength*S(sideRoad-17,sideRoad+6,d);
        // Keep the hill, suppress short hummocks under the plough and give
        // the first few metres beyond the berm a shallow roadside ditch.
        float drain=S(sideRoad-13,sideRoad-6,d)*S(sideRoad+5,sideRoad-6,d);
        y-=drain*.42f*strength;
        float rise=Max(0,away-3.1f);
        float grade=(med-.5f)*.143f+(big-.5f)*.125f;
        float broad=grade*Min(85,rise)+(big-.46f)*Min(230,rise)*.28f;
        float low=baseY-.81f+broad+3.46f*Sin(.00317f*s+side*1.76f+d*.012f)*S(12,155,d);
        float smooth=.6f+.35f*S(265,57,d);
        y=Lerp(y,low,open*smooth*.58f);
        y=Lerp(y,Max(2.84f+big*3,y),S(28,186,d)*strength);
        int kind=Crop(s,d*side);
        if(kind>0){
            trees*=1-open;
            dry=Lerp(dry,(kind>=2&&kind<=5?.64f:.12f)+small*.21f,open);
        }
        else if(d>sideRoad+13)trees=Max(trees,open*(.62f+.34f*med));
        else if(!Wood(s,d,side))trees*=.56f;
        if(d>431)return;
        foreach(var f in Farms){
            float along=s-f.S;
            if(Abs(along)>132||side*f.Side<0)continue;
            float lateral=d-Abs(f.Side);
            float level=S(125,69,Abs(along))*S(96,49,Abs(lateral));
            if(d<80)level*=S(17,66,d);
            y=Lerp(y,f.Height,level);
            trees*=1-level;
        }
    }
}
