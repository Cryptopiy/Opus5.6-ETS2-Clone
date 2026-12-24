using Godot;
using System;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

// Height of the actual rendered triangle, not the mathematical centreline.
// Keep the road ribbons and the contact patches on exactly the same samples.
public static class ContactPatch
{
    internal const int HalfRows=12;
    internal static Vector3 Ribbon(Section q,int i,float s)
    {
        float d=q.Half*i/HalfRows;
        float z=Abs(d);
        float u=Abs(Wrap(z-q.Median,q.Width)-q.Width*.5f);
        float track=S(.63f,.05f,Abs(u-.91f));
        float h=-track*.012f-.016f*Sat(z/q.Half)+.003f*Sin(s*.514f)*Sin(d*.62f);
        return q.P(d,h);
    }

    internal static Vector3 Slip(Section q,float side,float center,float lift)
    {
        float track=Abs(side-center);
        float y=-.015f-.007f*S(.33f,.027f,Abs(track-.91f));
        if(side<=q.Half+.02f)y=-.016f+.003f*Sin(q.S*.514f)*Sin(q.Half*.62f);
        return q.P(side,lift+y);
    }

    public readonly record struct Mark(float Height,Vector3 Normal,float Joint);

    // Shoot through the road in the direction of local spring travel. Heights
    // are relative to the reference plane of the relevant chassis.
    public static Mark Patch(this Route route,Vector3 centre,Vector3 up,float guess)
    {
        float s=route.Project(centre,guess);
        var q=route.Sample(s);
        int row=(int)Floor(s*.5f)*2;
        float delta=(centre-q.O).Dot(q.R);
        var start=route.Sample(row);
        var end=route.Sample(row+2);
        Vector3 a,b,c;
        float joint=0;
        if(delta>q.Half&&Spur.At(q).Active){
            var lo=Spur.At(start);var hi=Spur.At(end);
            bool common=Min(lo.Depth,hi.Depth)<Spur.Nose;
            float leftA=common?start.Half:lo.Center-Spur.Width;
            float leftB=common?end.Half:hi.Center-Spur.Width;
            float d=Lerp(leftA,leftB,(s-row)*.5f);
            float e=Lerp(lo.Outer,hi.Outer,(s-row)*.5f);
            int i=Math.Clamp((int)Floor((delta-d)*6/Max(.001f,e-d)),0,5);
            a=Slip(start,Lerp(leftA,lo.Outer,i/6f),lo.Center,lo.Lift)-centre;
            c=Slip(end,Lerp(leftB,hi.Outer,(i+1)/6f),hi.Center,hi.Lift)-centre;
            b=((c-a).Cross(-a).Dot(up)<0?
                Slip(start,Lerp(leftA,lo.Outer,(i+1)/6f),lo.Center,lo.Lift):
                Slip(end,Lerp(leftB,hi.Outer,i/6f),hi.Center,hi.Lift))-centre;
        }else{
            int i=Math.Clamp((int)Floor(delta/q.Half*HalfRows),-HalfRows,HalfRows-1);
            a=Ribbon(start,i,row)-centre;
            c=Ribbon(end,i+1,row+2)-centre;
            b=((c-a).Cross(-a).Dot(up)<0?Ribbon(start,i+1,row):Ribbon(end,i,row+2))-centre;
            float jointRange=Route.Expansion(s);
            joint=S(.297f,.208f,jointRange);
        }
        var normal=(b-a).Cross(c-a);
        float fraction=normal.Dot(up);
        if(Abs(fraction)<.00015f)return new Mark(0,up,0);
        float height=normal.Dot(a)/fraction;
        normal=(fraction<0?-normal:normal).Normalized();
        if(joint>0){
            height+=.0036f*joint;
        }
        return new Mark(height,normal,joint);
    }

    public static float Settle(this Route route,Vector3 centre,Vector3 up,float guess)
        =>route.Patch(centre,up,guess).Height;

    internal readonly record struct Travel(float Motion,float Flatten,float Loaded)
    {
        public float Air=>Max(0,Loaded-Flatten);
    }

    internal static Travel Deflect(Mark contact,Vector3 up,Dynamics drive,Axle type,int side,float shake)
    {
        bool semi=type==Axle.Semi;
        float load=type==Axle.Steering?.00128f*drive.Acceleration:-.00062f*drive.Acceleration;
        load-=side*drive.Lateral*.00118f;
        load=Math.Clamp(load,-.0052f,.0047f);
        if(semi)load*=.463f;
        load+=(21-Catalog.Tons[(int)drive.Build.Trailer])*(semi?.00059f:type==Axle.Power?.00022f:.00005f);
        float relative=contact.Height-.0036f+load-.00146f*contact.Joint+shake*.33f;
        float d=Math.Clamp(relative,-.062f,.068f);
        float low=(VehicleArt.Radius+d-contact.Height)*up.Dot(contact.Normal);
        float flat=Math.Clamp(low+.0032f,.474f,.523f);
        return new Travel(d,flat,low);
    }

    internal readonly record struct LoadedFootprint(Travel Travel,Vector3 Normal)
    {
        public Vector4 Plane=>new(Normal.X,Normal.Y,Normal.Z,Travel.Flatten);
    }

    // Sample the contact width as well as the centre. This is most visible
    // where an outer shoulder spans the break at the bottom of a rut.
    internal static LoadedFootprint Foot(this Route route,Vector3 bottom,Vector3 up,
        Vector3 outside,float s,Mark contact,float motion,float width)
    {
        float a=route.Settle(bottom-outside*width,up,s);
        float b=route.Settle(bottom+outside*width,up,s);
        var tangent=(outside+up*((b-a)/Max(.02f,2*width))).Normalized();
        var normal=contact.Normal.Slide(tangent).Normalized();
        float crown=Min(contact.Height,(a+b)*.5f);
        float cosine=up.Dot(normal);
        float low=(VehicleArt.Radius+motion-contact.Height)*cosine;
        float cap=(VehicleArt.Radius+motion-crown)*cosine;
        float flat=Math.Clamp(cap+.0024f,.472f,.525f);
        return new LoadedFootprint(new(motion,flat,low),normal);
    }

    internal static Vector4 Seat(this Route route,Transform3D pose,float s,Vehicle kind)
    {
        var spec=Fleet.Size(kind);
        float shift=Fleet.Trailing(kind)?.195f:Fleet.Large(kind)?.161f:spec.Radius*.419f;
        float width=spec.Width*.5f-shift;
        int direction=pose.Basis.Z.Dot(route.Sample(s).F)<0?1:-1;
        float centre=spec.Radius>.39f?.017f:.013f;
        float At(float side,float z){
            float ground=route.Settle(pose*V(side*width,0,z),pose.Basis.Y,s-direction*z);
            return Math.Clamp(ground-centre,-.094f,.06f);
        }
        return new(At(-1,spec.AxleA),At(1,spec.AxleA),At(-1,spec.AxleB),At(1,spec.AxleB));
    }
}
