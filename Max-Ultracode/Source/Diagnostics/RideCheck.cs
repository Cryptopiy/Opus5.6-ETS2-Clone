using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

public static class RideCheck
{
    // Test the same support function as the visible wheels. The extra residual
    // compares the tread cap against the road at either side of the wheel.
    public static (int Air,float Peak,float Where) Test(Route path,int count)
    {
        (int Air,float Peak,float Where) result=default;
        for(int variant=0;variant<count;variant++){
            Garage g=new(){Trailer=(Body)(variant%4)};
            g.Select((Tractor)(variant%3));
            var d=new Dynamics(path,g);
            d.Reset(Route.Start,19);
            d.Pilot(true);
            d.TakeRamps((variant/4)%2==1);
            int samples=0,steps=0,air=0;
            float peak=0,lift=0,drop=0,maxLoss=0,maxS=0,maxAt=0,peakS=0;
            float contactError=0,low=1,priorError=0;
            void AxleAt(Axle type,float width,float z)
            {
                bool tow=type==Axle.Semi;
                float at=tow?d.TrailS+d.Bogie-z:d.S-z;
                var pose=tow?d.TrailerPose:d.Pose;
                float distance=tow?d.TrailerDistance:d.Distance;
                float bounce=d.RoadFeedback*(tow?.17f:.27f);
                for(int side=-1;side<=1;side+=2){
                    samples++;
                    var p=pose*V(side*width,0,z);
                    var normal=pose.Basis.Y;
                    var contact=path.Patch(p,normal,at);
                    float shake=bounce*Sin(distance*.86f+z*.87f+side*.4f);
                    float angle=type==Axle.Steering?d.Steer/(1+d.Steer*side*.24f):0;
                    var outwards=pose.Basis*(RY(angle)*X*side);
                    var priorLoad=ContactPatch.Deflect(contact,normal,d,type,side,shake);
                    var rise=priorLoad.Motion;
                    void Proof(Vector3 origin,ContactPatch.Mark bed,float span,bool twin=false){
                        var sole=path.Foot(origin,normal,outwards,at,bed,rise,span);
                        var t=sole.Travel;
                        if(t.Air>.001f)air++;
                        if(t.Air>peak){peak=t.Air;peakS=d.S;}
                        float deflection=.533f-t.Loaded;
                        if(deflection>maxLoss){maxLoss=deflection;maxS=d.S;}
                        low=Min(low,deflection);
                        lift=Max(lift,t.Motion);drop=Min(drop,t.Motion);
                        if(steps%7!=0)return;
                        for(int i=-2;i<=2;i++){
                            if(i==0)continue;
                            var e=outwards*(i*span*.485f);
                            var patch=path.Patch(origin+e,normal,at);
                            // A road point relative to the hub is e + up*(road - pivot).
                            // The cap used in tyre.gdshader is the NEGATIVE projection.
                            float Separation(Vector3 n,float motion,float flat){
                                var roadPoint=e+normal*(patch.Height-motion-VehicleArt.Radius);
                                return -roadPoint.Dot(n)-flat;
                            }
                            if(!twin)priorError=Max(priorError,Separation(contact.Normal,priorLoad.Motion,priorLoad.Flatten));
                            float diff=Separation(sole.Normal,t.Motion,t.Flatten);
                            if(diff>contactError){contactError=diff;maxAt=d.S;}
                        }
                    }
                    if(type==Axle.Power){
                        samples++;
                        var mate=p-outwards*.337f;
                        var bed=path.Patch(mate,normal,at);
                        rise=(rise+ContactPatch.Deflect(bed,normal,d,type,side,shake).Motion)*.5f;
                        Proof(mate,bed,.128f,true);
                    }
                    Proof(p,contact,tow?.151f:.128f);
                }
            }
            float prior=d.S;
            for(int j=0;j<157000;j++){
                d.Tick(.034f,new DriverInput(),0,0,new Clearance(0,100));
                if(j%2==0){
                    steps++;
                    AxleAt(Axle.Steering,1.016f,-d.Truck.Base);
                    if(d.Truck.Tandem){
                        AxleAt(Axle.Power,1.034f,-.67f);AxleAt(Axle.Power,1.034f,.67f);
                    }else AxleAt(Axle.Power,1.034f,0);
                    for(int i=-1;i<=1;i++)AxleAt(Axle.Semi,1.012f,d.Bogie+i*1.325f);
                }
                if(d.Distance>29000&&prior<Route.Start&&d.S>=Route.Start)break;
                prior=d.S;
            }
            result=(result.Air+air,Max(result.Peak,peak),peak>result.Peak?peakS:result.Where);
            GD.Print(FormattableString.Invariant($"Footprint {variant} {g.Tractor}/{g.Trailer} {d.Distance:F1} m [{samples}] no support {air} peak {peak*1000:F2} at {peakS:F1}, spring motion {drop*1000:F2} .. {lift*1000:F2} mm, deflection {low*1000:F2}..{maxLoss*1000:F2} mm at {maxS:F1}, edges {contactError*1000:F2} mm at {maxAt:F1} (single tangent {priorError*1000:F2})"));
        }
        return result;
    }
}
