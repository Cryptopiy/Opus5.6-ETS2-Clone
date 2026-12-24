using Godot;
using System;
using static Kammweg.M;
using static System.MathF;
namespace Kammweg;
public sealed partial class Dynamics
{
    const float StepTime=1f/120;
    public void Tick(float seconds,DriverInput input,float wet,float snow,Clearance traffic)
    {
        if(seconds<=.000001f)return;
        Wreck?.Touches.Clear();wetRoad=wet;snowRoad=snow;
        int n=(int)Ceiling(seconds/StepTime);
        float dt=seconds/n;
        for(int i=0;i<n;i++)Advance(dt,input,wet,snow,traffic);
        Senders(seconds);
    }
    void Advance(float dt,DriverInput input,float wet,float snow,Clearance traffic)
    {
        thump=Max(thump-dt,0);
        FlashPhase=Wrap(FlashPhase+dt,.842f);FlashOn=FlashPhase<.418f;
        if(Wreck!=null){AfterImpact(dt);return;}
        if(Autodrive)input=Guidance(traffic);
        var q=route.Sample(S);
        bool hillHold=input.Parking||Handbrake;
        Gas=Damp(Gas,EngineRunning?Sat(input.Gas):0,7.4f,dt);
        Brake=Damp(Brake,hillHold?1:Sat(input.Brake),10.7f,dt);
        Automatic(dt);
        if(Brake>.39f&&Speed>1)brakeTank=Max(brakeTank,Brake);
        else if(brakeTank>.0f&&Brake<.12f){BrakeHiss++;brakeTank=0;}
        float speed=Abs(Velocity),sg=Reverse?-1:1;
        float limit=MaxSteer(speed);
        float steerTarget=limit*input.Wheel;
        float rate=Autodrive?9.8f:Abs(input.Wheel)<.1f?5.4f:3.88f;
        float step=dt*(Autodrive?.83f:.589f)/(1+.086f*speed);
        Steer=Mathf.MoveToward(Steer,Damp(Steer,steerTarget,rate,dt),step);
        float grip=1-.23f*wet-.39f*snow;
        float power=Truck.Hp*735.5f;
        float powerLimit=power*.883f/Max(3.1f,speed);
        float maxForce=Min(Reverse?36500:57200,powerLimit);
        float throttle=Gas*clutch*(1-S(Reverse?3.7f:32,Reverse?4.7f:34,speed));
        float applied=Max(.51f,1-.38f*Abs((Rpm-1380)/1060))*throttle;
        float drive=sg*maxForce*applied;
        float aero=3.78f*speed*speed;
        float coast=EngineRunning?(560+1750*S(720,1650,Rpm))*(1-Gas):0;
        float roll=TotalMass*9.81f*(.00592f+.002f*wet+.003f*snow);
        float friction=Min(1.1f,grip+.18f);
        float resistance=TotalMass*(Brake*(hillHold?7.2f:5.86f))*friction+roll+aero+coast;
        float dv=drive/TotalMass+9.81f*Pose.Basis.Z.Y;
        var predicted=Velocity+dv*dt;
        float v1=Mathf.MoveToward(predicted,0,resistance/TotalMass*dt);
        if(Abs(v1)<.05f && Gas<.13f)v1=0;
        if((v1<0&&!Reverse||v1>0&&Reverse)&&Gas>.12f&&EngineRunning)v1=0;
        float a=(v1-Velocity)/dt;
        Velocity=Math.Clamp(v1,-5.1f,35.9f);
        Acceleration=Damp(Acceleration,a,10,dt);
        float turn=Velocity*Tan(Steer)/Truck.Base;
        float limitYaw=grip*5.15f/Max(1,speed);
        turn=Math.Clamp(turn,-limitYaw,limitYaw);
        float yawRate=turn;
        float distance=Velocity*dt;
        float yaw=HeadingAngle+turn*dt*.5f;
        rear+=Heading(yaw)*distance;
        HeadingAngle=Rad(HeadingAngle+turn*dt);
        Distance+=distance;
        S=route.Project(rear,S+distance);
        q=route.Sample(S);
        Offset=(rear-q.O).Dot(q.R);
        // Keep the entire front and rear outside the rails while allowing overtaking in open lanes.
        float edge=q.Half-1.487f;
        float inside=q.Split>.72f?1.622f:-edge;
        var junction=Spur.At(q);
        float axis=Yaw(q.F);
        if(!junction.Active) Branch=false;
        else if(!junction.Separate){
            Branch=Offset>q.Half-.242f;
            edge=junction.Outer-1.487f;
        }else if(Branch){
            axis=RampYaw(q);
            edge=junction.Outer-1.546f;
            inside=junction.Center-Spur.Width+1.546f;
        }
        if(InTest){inside=TestLane(q)-.85f;edge=TestLane(q)+.85f;Tow(dt);}
        float diff=Rad(HeadingAngle-axis);
        float nose=-Sin(diff)*(Truck.Base+Truck.Tip-.27f);
        float min=inside-Min(nose,0),max=edge-Max(nose,0);
        if(min>max){
            HeadingAngle=axis;min=inside;max=edge;
        }
        if(Offset<min||Offset>max){
            float aim=Math.Clamp(Offset,min,max);
            bool hit=Offset<min&&diff>0||Offset>max&&diff<0;
            if(hit&&speed>.23f){
                if(lowV<=0){Contacts++;Velocity*=Max(.31f,1-.89f*Abs(Sin(diff)));lowV=.33f;}
                HeadingAngle=axis+diff*Exp(-14*dt);
                Steer*=Exp(-13*dt);Velocity*=Exp(-.64f*dt);
            }
            Offset=aim;
            rear=Spur.Position(q,Offset);
        }
        lowV=Max(0,lowV-dt);
        Pose=PoseAt(q,Offset,HeadingAngle,Truck.Base);
        rear=Pose.Origin;
        Follow(dt,false);
        Lateral=Damp(Lateral,yawRate*Velocity,7.2f,dt);
        bounceClock+=dt;
        float vibration=EngineRunning?.00083f*Sin(bounceClock*(Rpm/60)*PI):0;
        float ride=S(.1f,15,speed);
        float bump=(Sin(S*.72f)*.0063f+Sin(S*1.644f)*.0034f+Sin(S*2.519f)*.0015f)*ride;
        float across=S(1.36f,0,Route.Expansion(S+Truck.Base));
        float off=S(1.56f,0,Route.Expansion(S));
        bump+=(.026f*across+.021f*off)*ride;
        if(Abs(Offset)>q.Line&&!Branch)bump+=Sin(S*3.68f)*ride*.023f;
        RoadFeedback=bump;
        Spring(ref Pitch,ref pitchVel,Acceleration*.0044f+bump*.34f+.012f*ride*(across-off),57,9.3f,dt);
        Spring(ref Roll,ref rollVel,-Lateral*.0128f+bump*.27f,51,8.1f,dt);
        Spring(ref Vertical,ref heaveVel,bump,123,12,dt);
        BodyBounce=Vertical+vibration;
        if(InTest&&Velocity>0&&Abs(Route.Diff(Route.Impact,S))<40)Approach(dt);
    }
}
