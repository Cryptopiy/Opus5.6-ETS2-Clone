using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // The full-length stays and towers are permanent landmarks. Individual
    // nuts and the bellows at the pin joints follow the normal proximity pass.
    void PrepareStays()
    {
        foreach(var role in new[]{"sheath","union_metal","bearing_pad"}){
            var surface=mats.Custom(role,"tendon",true);
            surface.SetShaderParameter("kind",role=="sheath"?0:role=="union_metal"?1:2);
            surface.SetShaderParameter("zinc",mats.Tex("zinc.png"));
            surface.SetShaderParameter("oxide",mats.Tex("oxidation.jpg"));
            surface.SetShaderParameter("water",mats.Tex("beading.png"));
            surface.SetShaderParameter("freckle",mats.Tex("noise.png"));
        }
        var cast=mats.Custom("slipform","slipform");
        cast.SetShaderParameter("form",mats.Tex("slab.jpg"));
        cast.SetShaderParameter("gravel",mats.Tex("gravel.jpg"));
        cast.SetShaderParameter("tieform",mats.Tex("tieform.png"));
        cast.SetShaderParameter("sand",mats.Tex("pitted.png"));
        cast.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        var q=route.Sample(8970);
        cast.SetShaderParameter("axis",RY(Yaw(q.F)).X);
        cast.SetShaderParameter("datum",Flat(q.O));
        foreach(bool upper in new[]{false,true}){
            string key=upper?"crown_bolt":"stay_bolt";
            string bracket=upper?"clevis":"boot";
            var body=Ferrule(upper,out Model seals);
            Models.Add(bracket,body,418);
            Models.Add(key,seals,165,0,GeometryInstance3D.ShadowCastingSetting.On,VehicleArt.Fine);
            Detail.Filter(bracket,Models[bracket],296);
            Detail.Filter(key,Models[key],84);
        }
        Models.Add("slipper",Shoe(false),511);
        Models.Add("slipper_kit",Shoe(true),106,0,GeometryInstance3D.ShadowCastingSetting.On,VehicleArt.Fine);
        Detail.Filter("slipper",Models["slipper"],348);
        Detail.Filter("slipper_kit",Models["slipper_kit"],91);
        foreach(int s in new[]{8970,9300}){
            Piece p=new(){First=s/Block*Block, Soil=new(),Road=new()};
            CableTower(p,s);
            var fixedParts=new Node3D{Name="Crossing"+s};root.AddChild(fixedParts);
            if(p.Built.Faces>0)p.Built.Put(fixedParts,mats,"Main span");
            if(p.Soil.Faces>0)p.Soil.Put(fixedParts,mats,"Foundation",default,1024).CastShadow=GeometryInstance3D.ShadowCastingSetting.DoubleSided;
            if(p.Near.Faces>0)p.Near.Put(fixedParts,mats,"Galleries").VisibilityRangeEnd=594;
            if(p.Close.Faces>0)p.Close.Put(fixedParts,mats,"Service",default,VehicleArt.Fine).VisibilityRangeEnd=316;
            Models.Put(fixedParts,p.Group,Detail,-s);
        }
    }

    static Model Ferrule(bool upper,out Model seals)
    {
        Model kit=new();
        seals=new();
        var collar=kit["union_metal"];
        var sleeve=kit["bearing_pad"];
        var ring=seals["union_metal"];var rubber=seals["bearing_pad"];
        uint steel=0x9b9e9c,dim=0x625e54;
        float start=upper?.047f:.119f;
        collar.Lathe(default,Y,[(-.056f,.172f),(.064f,.201f),(start,.208f),(start+.018f,.226f),
            (start+.033f,.226f),(start+.039f,.213f),(start+.039f,.151f)],0x807d72,22,false);
        float end=start+(upper?.16f:.236f);
        sleeve.Rod(Y*(start+.03f),Y*end,.16f,0x1f2020,21,false);
        int folds=upper?3:5;
        for(int i=0;i<folds;i++){
            float y=start+.046f+i*.038f;
            rubber.Lathe(Y*y,Y,[(0,.158f),(.003f,.173f),(.012f,.181f),(.021f,.179f),(.029f,.17f),(.034f,.156f)],0x292a2b,27,true);
        }
        collar.Lathe(Y*end,Y,[(-.012f,.161f),(-.012f,.206f),(-.007f,.212f),(.026f,.212f),(.03f,.206f),
            (.031f,.186f),(.055f,.176f),(.072f,.174f)],steel,22,false);
        float run=upper?1.174f:1.482f;
        collar.Lathe(Y*end,Y,[(.052f,.174f),(.111f,.17f),(run-.163f,.143f),(run-.021f,.144f)],upper?0x858785u:0x555c61u,22);
        collar.Lathe(Y*(end+run),Y,[(-.031f,.144f),(-.026f,.155f),(-.014f,.157f),(.017f,.157f),(.023f,.151f),(.023f,.116f)],0xaaa799,23,false);
        sleeve.Rod(Y*(end+run+.018f),Y*(end+run+.031f),.131f,0x4d483e,23);
        for(int i=0;i<16;i++){
            Vector3 n=Heading(i*Tau/16);
            var pos=n*.195f+Y*(start+.039f);
            ring.Rod(pos-Y*.004f,pos+Y*.006f,.0206f,dim,11,false);
            ring.Rod(pos+Y*.005f,pos+Y*.023f,.0164f,steel,6);
            var lug=n*.21f+Y*(end+.012f);
            ring.Rod(lug-n*.004f,lug+n*.004f,.0142f,dim,11,false);
            ring.Rod(lug+n*.003f,lug+n*.015f,.0117f,0x989381,6);
        }
        for(int i=-1;i<=1;i+=2){
            var line=V(0,end+.049f,.17f*i);
            ring.Rod(line,line+Y*(run-.099f)-Z*(.028f*i),.0042f,0x787263,5,false);
        }
        return kit;
    }
    static Model Shoe(bool close)
    {
        Model kit=new();
        var casing=kit["union_metal"];
        var mach=kit["bearing_pad"];
        if(!close){
            mach.Box(-Y*.036f,V(.656f,.036f,1.092f),0x3e3a32);
            casing.Round(default,V(.639f,.049f,1.078f),.0042f,0x93938b,1);
            // Convex bell blends the inclined tube seat into the flat shoe.
            casing.Lathe(default,Y,[(.022f,.258f),(.032f,.255f),(.086f,.227f),(.132f,.201f),
                (.256f,.184f),(.325f,.136f),(.377f,.071f),(.397f,.001f)],0x8c8a83,19);
            for(int side=-1;side<=1;side+=2){
                var brace=X*(.159f*side)+Y*.022f;
                casing.Plate([brace+Z*.341f,brace+Y*.213f,brace-Z*.341f],X*(.023f*side),0x89887f);
            }
        }
        for(int side=-1;side<=1;side+=2)for(int j=-1;j<=1;j++){
            var bolt=X*(.257f*side)+Z*(.435f*j)+Y*.0218f;
            if(close){
                casing.Rod(bolt,bolt+Y*.012f,.054f,0x564f42,17);
                casing.Lathe(bolt,Y,[(.047f,.022f),(.08f,.022f),(.084f,.018f),(.084f,.0001f)],0x858071,12,false);
                for(int v=0;v<4;v++)casing.Rod(bolt+Y*(.05f+v*.008f),bolt+Y*(.054f+v*.008f),.024f,0x46433c,12,false);
            }else{
                casing.Lathe(bolt,Y,[(.011f,.034f),(.014f,.039f),(.044f,.039f),(.048f,.036f),(.048f,.004f)],0x908676,6,false);
            }
        }
        return kit;
    }
    static void AboveDeck(Piece p,Section tie,int i,Vector3 start,Vector3 top)
    {
        var m=p.Built;
        Vector3 u=(top-start).Normalized();
        var n=(tie.R-u*u.Dot(tie.R)).Normalized();
        var head=new Basis(n,u,n.Cross(u));
        foreach(var key in new[]{"boot","stay_bolt"})p.Group.Place(key,start,head);
        foreach(var key in new[]{"clevis","crown_bolt"})p.Group.Place(key,top,head*RX(PI));
        m["sheath"].Rod(start,top,.117f,0xdbd9d3,18,false,-1,1f);
        // Drilled sole with neoprene pad, tapers and a pair of steel cheeks.
        var axis=tie.Basis;
        var origin=tie.P(i*(tie.Half+1.178f),.14f);
        var foot=m["slipform"];var nuts=p.Close["galva"];
        foot.Box(tie.P(i*(tie.Half+.949f),-.513f),V(1.295f,.849f,1.376f),0xc9c3b9,axis);
        foot.Round(origin-axis.Y*.396f,V(.661f,.696f,1.216f),.026f,0xd1cdc0,1,axis);
        p.Group.Place("slipper",origin,axis);p.Group.Place("slipper_kit",origin,axis);
        var socket=p.Near["galva"];
        Vector3 outwards=Flat(top-start).Normalized() * -1;
        socket.Rod(top-outwards*.095f,top+outwards*.018f,.384f,0x736e60,22,true);
        socket.Rod(top+outwards*.017f,top+outwards*.054f,.361f,0x89857a,22,true);
        var cross=outwards.Cross(Y).Normalized();
        for(int j=0;j<20;j++){
            float angle=j*Tau/20;
            var at=top+.306f*(Y*Sin(angle)+cross*Cos(angle))+outwards*.05f;
            nuts.Rod(at,at+outwards*.033f,.021f,0x564f44,6);
        }
    }
}
