using Godot;
using System;
using static Kammweg.M;
namespace Kammweg;

public static partial class People
{
    /// <summary>Кто есть кто: голова, комплект одежды и краски. 0 - цвет из готового листа.</summary>
    public sealed record Figure(string Outfit,string Head,uint Coat=0xffffff,uint Pants=0xffffff,uint Accent=0xffffff,uint Skin=0xc79478,float Size=1,uint Dye=0)
    {
        public float Seed=0;
        internal uint Paint(int k)=>k switch{0=>Coat,1=>Pants,2=>Accent,_=>Skin};
    }
    const uint Fair=0xd0a088,Ruddy=0xc99078,Tan=0xb98364,Olive=0xa9754f,Deep=0x6b4632,Pale=0xdcb29c;
    // Деревня и порт. Одинаковых сочетаний нет
    public static readonly Figure[] Folk=[
        new("wax","mann",0x4d2f1d,0x33435e,Skin:Ruddy),
        new("cardi","frau",0x6e2330,0x4b3a44,0x2b2528,Fair),
        new("rain","alter",0x6f736d,0x3d4046,0x35322d,Ruddy),
        new("parka","brille",0x27467a,0x2f3640,0x7b7f86,Olive),
        new("trench","jung",0xb48d5e,0x2b3242,0xa8433c,Pale),
        new("hoodie","teen",0x6b7f8c,0x3a3f4a,0x8d3b2c,Fair,.97f),
        new("trench","oma",0x5b3f52,0x3a3236,0xc9b48c,Pale,.95f),
        new("wax","fahrer",0x39423a,0x57493b,Skin:Tan),
        new("parka","dunkel",0x5a5f3e,0x4b4438,0x6b4a30,Deep,1.02f),
        new("quilt","oma",0x2f3f5c,0x4a4038,0xb9a07a,Pale,.97f),
        new("quilt","frau",0x43503a,0x34466b,0x9c8160,Fair),
        new("kid","kind",0xd9a21f,0x2f4f7d,0xc23b34,Pale),
        new("rain","polier",0x2c3648,0x4a4640,0x35322d,Tan,1.01f),
        new("hoodie","wache",0x6a5f54,0x2b3038,0x39503f,Fair,1.02f),
        new("cardi","jung",0x7f9a93,0x39425a,0x23262e,Pale)];
}
public static partial class People
{
    static readonly Figure[] dockers=[
        new("dock","fahrer_h",0xd9e02a,0x25303f,0xf0b91e,Tan),new("dock2","polier_h",0xff6a14,0x2a3140,0xe8e6de,Ruddy),new("dock","dunkel_h",0xff6a14,0x25303f,0xe8a21c,Deep),
        new("dock2","mann_h",0xd9e02a,0x2f3136,0x2d6fb8,Ruddy,1.02f),new("dock","brille_h",0xd9e02a,0x1f2a38,0xf2efe4,Olive,.98f),new("dock","wache_h",0xff6a14,0x2a3444,0xd8392b,Fair)];
    public static Figure Docker(int id)=>dockers[id%6]with{Seed=Hash(id*31+7)*10};
    public static Figure Seated(int id)=>dockers[id%6]with{Outfit="docksit",Seed=Hash(id*17+3)*10};
}
public static partial class People
{
    static readonly Figure[] farmers=[new("farmsit","alter_c",0xffffff,0x33435e,0x4a5a3a,Ruddy),new("farmsit","polier_c",0xffffff,0x3a4a3a,0x7a2f2a,Tan),new("farmsit","mann",0xffffff,0x2f3f58,0x8a7a5a,Ruddy)];
    static readonly Figure[] cranemen=[new("docksit","brille",0xd9e02a,0x25303f,0xf0b91e,Olive),new("docksit","mann",0xff6a14,0x2a3140,0xe8e6de,Ruddy),new("docksit","fahrer",0xd9e02a,0x2f3136,0x2d6fb8,Tan),new("docksit","dunkel_h",0xff6a14,0x25303f,0xe8a21c,Deep)];
    public static Figure Farmer(int id)=>farmers[id%3]with{Seed=Hash(id*41+11)*10};
    public static Figure Craneman(int id)=>cranemen[(id%4+4)%4]with{Seed=Hash(id*23+5)*10};
    internal static Figure Trucker(Tractor type)=>new("drivesit","fahrer_c",type==Tractor.Veldra?0x3d4a5eu:type==Tractor.Rovant?0x5c5140u:0x4b4a49u,0x2b3a52,type==Tractor.Veldra?0x2a3550u:type==Tractor.Rovant?0x3b352cu:0x2c2d30u,Tan){Seed=3.7f};
}
public static partial class People
{
    static readonly Figure[] officers=[new("police","wache_p",0xe2e62c,0x131a28,0xffffff,Fair),new("police","fahrer_p",0xe2e62c,0x131a28,0xffffff,Tan,.985f)];
    public static Figure Officer(int id)=>officers[id%2]with{Seed=Hash(id*29+13)*10};
}
