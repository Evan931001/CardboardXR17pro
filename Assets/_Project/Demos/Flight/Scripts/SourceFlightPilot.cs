using UnityEngine;
using static CardboardXR.Demos.Flight.SourceFlightPhysics;
namespace CardboardXR.Demos.Flight
{
    // Original AP control loops: commands control surfaces, never overwrites aircraft pose.
    public sealed class SourceFlightPilot
    {
        public bool on, hold, done;
        public string phase="",message="自動駕駛關閉";
        public float heading,altitude=500,speed=80;
        float iThr,eI,cruise,toHdg,toX;bool savedAssist;
        static float Wrap(float a)=>Mathf.DeltaAngle(0,a*Mathf.Rad2Deg)*Mathf.Deg2Rad;
        static float Track(SourceFlightPhysics s)=>new Vector2(s.v.x,s.v.z).magnitude>8?Mathf.Atan2(s.v.x,-s.v.z):s.hdg;
        public bool Hold(SourceFlightPhysics s){if(s.onGround)return false;Begin(s);hold=true;phase="hold";heading=Track(s);altitude=s.p.y;speed=Clamp(Mathf.Round(s.IAS/5)*5,60,120);return true;}
        void Begin(SourceFlightPhysics s){if(!on)savedAssist=s.assist;on=true;done=false;iThr=s.thr;eI=0;}
        public void Auto(SourceFlightPhysics s)
        {
            Begin(s);hold=false;float max=0;
            for(int i=0;i<=40;i++)max=Mathf.Max(max,s.Ground(Mathf.Lerp(s.p.x,2500,i/40f),Mathf.Lerp(s.p.z,-2150,i/40f)));
            cruise=Mathf.Max(420,max+180);phase=s.onGround?"takeoff":"enroute";toHdg=s.hdg;toX=s.p.x;
        }
        public void Off(SourceFlightPhysics s){if(on)s.assist=savedAssist;on=false;hold=false;phase="";message=done?"已停妥":"手動駕駛";}
        void Pitch(SourceFlightPhysics s,float dt,float vs){float err=(vs-s.v.y)/Mathf.Max(s.V,15);eI=Clamp(eI+.8f*err*dt,-.6f,.6f);s.elevator=Clamp(3*err+eI-.5f*s.w.x,-1,1);float d=eI*Mathf.Min(1,.4f*dt);eI-=d;s.trim=Clamp(s.trim+d*2.67f,-1,1);}
        void Attitude(SourceFlightPhysics s,float a)=>s.elevator=Clamp(3*(a-s.pitch)-.8f*s.w.x,-1,1);
        void Roll(SourceFlightPhysics s,float a){s.aileron=Clamp(1.8f*(a-s.bank)+.6f*s.w.z,-1,1);s.rudder=Clamp(4*s.beta,-.6f,.6f);}
        void Turn(SourceFlightPhysics s,float h,float max)=>Roll(s,Clamp(1.2f*Wrap(h-Track(s)),-max,max));
        void Throttle(SourceFlightPhysics s,float dt,float target){float err=target-s.IAS,raw=.04f*err+iThr;s.throttle=Mathf.Clamp01(raw);if((raw<1||err<0)&&(raw>0||err>0))iThr=Mathf.Clamp01(iThr+.012f*err*dt);}
        float Protect(SourceFlightPhysics s,float vs,float sp){if(s.throttle>=.97f&&s.IAS<sp-4)vs-=.4f*(sp-4-s.IAS);if(s.throttle<=.05f&&s.IAS>sp+6)vs+=.3f*(s.IAS-sp-6);return vs;}
        void Steer(SourceFlightPhysics s,float h,float x)=>s.rudder=Clamp(1.5f*Wrap(h-s.hdg)+.02f*(x-s.p.x)+.6f*s.w.y,-1,1);
        public void Step(SourceFlightPhysics s,float dt)
        {
            if(!on||s.crashed)return;s.assist=false;s.brake=0;
            if(hold){if(s.onGround){Off(s);return;}Turn(s,heading,25*Mathf.Deg2Rad);Throttle(s,dt,speed);Pitch(s,dt,Protect(s,Clamp(.3f*(altitude-s.p.y),-3.2f,3.5f),speed));message="保持航向／高度／速度";return;}
            float gh=s.Ground(s.p.x,s.p.z),agl=s.p.y-1.45f-gh,dAlong=s.p.z+8650,xte=s.p.x-2500;
            switch(phase)
            {
                case "takeoff":
                    s.flapTarget=1/3f;s.throttle=iThr=1;Steer(s,toHdg,toX);s.rudder=Clamp(s.rudder,-.6f,.6f);
                    if(s.onGround){if(s.IAS>=56)Attitude(s,.15f);else s.elevator=0;}
                    else{Attitude(s,.16f);Roll(s,Clamp(1.2f*Wrap(toHdg-Track(s)),-.15f,.15f));if(agl>25)phase="climb";}
                    message="起飛滾行";break;
                case "climb":case "enroute":case "orbit":
                    float dx=2500-s.p.x,dz=-2150-s.p.z,dist=Mathf.Sqrt(dx*dx+dz*dz);
                    if(phase=="climb"){if(agl>90&&s.IAS>70)s.flapTarget=0;Turn(s,toHdg,.3f);if(agl>130)phase="enroute";}
                    else if(phase=="orbit"){Roll(s,20*Mathf.Deg2Rad);if(s.p.y<cruise+30)phase="enroute";}
                    else{if(!s.onGround&&dAlong>1800&&dAlong<8300&&Mathf.Abs(xte)<3500&&agl>60&&s.p.y<cruise+80)phase="final";if(dist<4000&&s.p.y>cruise+70)phase="orbit";Turn(s,Mathf.Atan2(dx,-dz),25*Mathf.Deg2Rad);if(s.flapTarget>0&&s.IAS<100)s.flapTarget=0;}
                    float sp=s.p.y<cruise-30?78:phase=="orbit"?80:85;Throttle(s,dt,sp);if(s.p.y<cruise-30&&s.IAS>60)s.throttle=Mathf.Max(s.throttle,.95f);
                    Pitch(s,dt,Protect(s,Clamp(.3f*(cruise-s.p.y),-3.2f,3.5f),sp));message=phase=="orbit"?"盤旋下降":phase=="climb"?"爬升":$"航向 B 機場（距進場點 {dist/1000:0.0} km）";break;
                case "final":
                    float tan=Mathf.Tan(3*Mathf.Deg2Rad),altReq=gh+3.45f+Mathf.Max(0,dAlong)*tan;
                    Turn(s,Clamp(-.0025f*xte,-.7f,.7f),(dAlong>2500?25:12)*Mathf.Deg2Rad);
                    float vs=Clamp(.2f*(Mathf.Min(cruise,altReq)-s.p.y)+(altReq<cruise?-Mathf.Max(0,-s.v.z)*tan:0),-3.5f,3.5f);
                    float target=85,fl=0;if(dAlong<6200){target=78;fl=1/3f;}if(dAlong<4800){target=70;fl=2/3f;}if(dAlong<3400){target=64;fl=1;}
                    float lim=fl>=1?85:fl>=2/3f?90:95;if(fl>s.flapTarget&&s.IAS<lim)s.flapTarget=fl;
                    Throttle(s,dt,target);Pitch(s,dt,vs);message=$"最終進場　下滑道 {s.p.y-altReq:0} m／中線 {xte:0} m";
                    if(dAlong<900&&(Mathf.Abs(xte)>90||Mathf.Abs(s.p.y-altReq)>35))phase="goaround";else if(agl<9)phase="flare";if(s.onGround)phase="rollout";break;
                case "flare":
                    s.throttle=iThr=0;Roll(s,Clamp(1.2f*Wrap(Clamp(-.0025f*xte,-.3f,.3f)-Track(s)),-.14f,.14f));s.rudder=Clamp(3*Wrap(-s.hdg),-.5f,.5f);Pitch(s,dt,-(.25f+.12f*Mathf.Max(agl,0)));message="拉平";if(s.onGround)phase="rollout";break;
                case "rollout":
                    s.throttle=0;Steer(s,0,2500);float gs=new Vector2(s.v.x,s.v.z).magnitude;Attitude(s,s.IAS>30?.06f:0);if(gs<28)s.brake=1;if(gs<18)s.flapTarget=0;message="滑行煞車";if(gs<1){done=true;Off(s);s.brake=1;}break;
                case "goaround":
                    s.throttle=iThr=1;s.flapTarget=1/3f;Turn(s,Clamp(-.0025f*xte,-.3f,.3f),.2f);Pitch(s,dt,Protect(s,2.8f,70));message="進場不穩，重飛";if(agl>80&&s.IAS>62){s.flapTarget=0;phase="enroute";}break;
            }
        }
    }
}
