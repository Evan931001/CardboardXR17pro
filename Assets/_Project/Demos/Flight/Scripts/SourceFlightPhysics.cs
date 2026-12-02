using System;
using UnityEngine;

namespace CardboardXR.Demos.Flight
{
    // Source-coordinate implementation of Reference/Flight/original.html, FS closure.
    // Keep the original right-handed x/east, y/up, z/south coordinates inside this model.
    // Only the presentation boundary reflects Z; do not mix Unity angular conventions here.
    public sealed class SourceFlightPhysics
    {
        public Vector3 p, v, w;
        public Quaternion q = Quaternion.identity;
        public float t, pitch, bank, hdg, alpha, beta, V, rho = 1.225f;
        public float thr, flap, fuel = 120, nz, nzf = 1, airT, vPrevY;
        public float elevator, aileron, rudder, throttle, brake, flapTarget, trim;
        public bool assist = true, onGround = true, crashed, wasOnGround = true, inStall;
        public bool stallWarn, engineOut;
        public string crashMessage;
        public float stall, touchdownSink;
        public int touchdownCount, dropDir = 1;
        public float IAS => V * Mathf.Sqrt(rho / 1.225f) * 1.943844f;
        public Func<float, float, float> Ground = (_, _) => 30;
        public Func<Vector3, string> Obstacle;
        public Func<Vector3, float, Vector3> Wind = (_, _) => Vector3.zero;
        static readonly Vector3[] Gear = { new(0,-1.45f,-1.55f), new(-1.25f,-1.45f,.25f), new(1.25f,-1.45f,.25f) };
        static readonly Vector3[] Solid = {new(0,-.35f,4.9f),new(0,-.95f,-3.25f),new(0,-.95f,.6f),new(0,-.3f,-3),new(-5.5f,1.15f,-.3f),new(5.5f,1.15f,-.3f),new(0,1.7f,4.6f)};
        static readonly string[] SolidNames = {"機尾","螺旋槳","機腹","機鼻","左翼尖","右翼尖","垂直尾翼"};
        static readonly Vector3[] Obst = {Vector3.zero,new(0,0,-3.2f),new(0,.4f,5),new(-5.5f,1.15f,-.3f),new(5.5f,1.15f,-.3f),new(0,-1,0)};
        public static float Clamp(float x,float a,float b) => Mathf.Clamp(x,a,b);
        public static float Smooth(float a,float b,float x) {x=Mathf.Clamp01((x-a)/(b-a));return x*x*(3-2*x);}
        public static Vector3 Render(Vector3 x) => new(x.x,x.y,-x.z);
        public static Quaternion Render(Quaternion x) => new(-x.x,-x.y,x.z,x.w);
        public void Reset(bool airborne)
        {
            p=new Vector3(0,airborne?944:31.38f,airborne?700:905); q=Quaternion.identity;
            v=airborne?new Vector3(0,0,-90/1.943844f):Vector3.zero;w=Vector3.zero;
            fuel=120;t=0;flap=flapTarget=0;brake=airborne?0:1;
            thr=throttle=airborne?.62f:0; elevator=aileron=rudder=0;
            onGround=wasOnGround=!airborne; airT=airborne?10:0;
            crashed=inStall=stallWarn=engineOut=false;touchdownSink=0;crashMessage="";stall=0;nzf=1;touchdownCount=0;
            trim=airborne?TrimFor(90):.1f;V=v.magnitude;rho=Density(p.y);Attitude();
        }
        static float Density(float h)=>1.225f*Mathf.Pow(Mathf.Max(.2f,1-2.2558e-5f*h),4.2559f);
        float TrimFor(float kt) {float speed=kt/1.943844f;float cl=2*(1000+.72f*fuel)*9.80665f/(Density(p.y)*speed*speed*16.2f);return Clamp(((cl-.31f)/4.6f-.08f)/.1f,-1,1);}
        public void Crash(string reason) {if(crashed)return;crashed=true;crashMessage=reason;}
        public void Step(float dt)
        {
            if(crashed)return;
            t+=dt;float mass=1000+.72f*fuel,mg=mass*9.80665f;
            flap+=Clamp(flapTarget-flap,-.12f*dt,.12f*dt);thr+=(throttle-thr)*Mathf.Min(1,dt*3);
            engineOut=fuel<=0;float power=engineOut?0:.07f+.93f*thr;
            if(!engineOut)fuel=Mathf.Max(0,fuel-(6+38*power)/3600*dt);
            rho=Density(p.y);float sigma=rho/1.225f;
            Quaternion qi=Quaternion.Inverse(q);Vector3 vb=qi*(v-Wind(p,t));V=vb.magnitude;
            float qb=.5f*rho*V*V;
            alpha=V>1?Mathf.Atan2(-vb.y,-vb.z):0;beta=V>1?Mathf.Asin(Clamp(vb.x/V,-1,1)):0;
            stall=Smooth(0,.12f,Mathf.Max(alpha-.28f,-.24f-alpha,0));
            stallWarn=!onGround&&V>8&&(alpha>.23f||alpha<-.19f);
            if(stall>.05f&&!inStall){inStall=true;dropDir=UnityEngine.Random.value<.5f?-1:1;}
            if(stall<.02f)inStall=false;
            Vector3 fb=Vector3.zero;
            if(V>1)
            {
                float cl=(.31f+.45f*flap+4.6f*Clamp(alpha,-.24f,.28f))*(1-stall)+Mathf.Sin(2*alpha)*stall;
                float cd=.038f+.04f*flap+.055f*cl*cl+1.1f*Mathf.Pow(Mathf.Sin(alpha),2)*stall+.6f*Mathf.Pow(Mathf.Sin(beta),2);
                Vector3 av=vb/V;float ly=-av.z,lz=av.y,len=Mathf.Sqrt(ly*ly+lz*lz);if(len==0)len=1;
                float lift=qb*16.2f*cl,drag=qb*16.2f*cd;
                fb=new Vector3(-av.x*drag+qb*16.2f*(-.31f*beta),ly/len*lift-av.y*drag,lz/len*lift-av.z*drag);
            }
            float lapse=Clamp(1.12f*sigma-.12f,.3f,1);
            fb.z-=engineOut?-60:Mathf.Min(2100*power*lapse,.70f*119000*power*lapse/Mathf.Max(V,8));
            float nzAero=fb.y/mg,qc=.5f*rho*(V*V+144*power*power),vd=Mathf.Max(V,12);
            Attitude();float a=aileron,r=rudder,rollRate=-w.z;
            if(assist&&!onGround&&V>15){r+=Clamp(3*beta,-.5f,.5f);if(Mathf.Abs(a)<.05f&&Mathf.Abs(bank)<.61f)a+=Clamp(-1.4f*bank-.5f*rollRate,-.7f,.7f);}
            a=Clamp(a,-1,1);r=Clamp(r,-1,1);
            float cm=-1.05f*(alpha-(.08f+.10f*trim-.095f*flap))-12*w.x*1.5f/(2*vd)-.15f*stall;
            float mx=qb*16.2f*1.5f*cm+qc*16.2f*1.5f*.28f*elevator*(1-.3f*stall);
            float rr=-w.y,cn=.075f*beta-.20f*rr*11/(2*vd)-.012f*a;
            float my=-(qb*16.2f*11*cn+qc*16.2f*11*.03f*r-700*power*Mathf.Clamp01(1-V/45));
            float clm=-.09f*beta-.47f*rollRate*11/(2*vd)+.10f*rr*11/(2*vd);
            float mr=qb*16.2f*11*clm+qc*16.2f*11*.05f*a*(1-.8f*stall);
            if(!onGround){float bf=Smooth(-.07f,.03f,alpha-.28f);mx+=qb*16.2f*1.5f*.02f*Mathf.Sin(t*31)*Mathf.Sin(t*17.3f)*bf;mr+=qb*16.2f*11*.012f*Mathf.Sin(t*23)*bf+stall*dropDir*.05f*qb*16.2f*11;}
            Vector3 torque=new(mx,my,-mr),fw=Vector3.zero,ww=q*w;bool wheel=false;
            for(int i=0;i<3;i++)
            {
                Vector3 lever=q*Gear[i],point=p+lever;float d=Ground(point.x,point.z)-point.y;if(d<=0)continue;
                Vector3 vi=Vector3.Cross(ww,lever)+v;
                float n=(i==0?38000:70000)*Mathf.Min(d,.35f)-(i==0?4200:8000)*vi.y;if(d>.35f)n+=400000*(d-.35f);
                n=Clamp(n,0,7*mg);if(n<=0)continue;wheel=true;
                Vector3 f=q*Vector3.back;f.y=0;if(f.sqrMagnitude<1e-4f)f=Vector3.back;f.Normalize();Vector3 rt=new(-f.z,0,f.x);
                if(i==0){float angle=.45f*rudder;Vector3 old=f;f=old*Mathf.Cos(angle)+rt*Mathf.Sin(angle);rt=rt*Mathf.Cos(angle)-old*Mathf.Sin(angle);}
                float fl=-n*(.025f+(i>0?brake*.6f:0))*(float)Math.Tanh(Vector3.Dot(vi,f)/.25f);
                float fr=-n*.9f*(float)Math.Tanh(Vector3.Dot(vi,rt)/.35f);
                Vector3 force=Vector3.up*n+f*fl+rt*fr;fw+=force;torque+=Vector3.Cross(Gear[i],qi*force);
            }
            onGround=wheel;
            if(wheel){if(!wasOnGround&&airT>1){touchdownSink=-vPrevY;if(touchdownSink>5.5f)Crash($"著陸衝擊過大（{touchdownSink*196.85f:0} fpm），起落架損毀");else touchdownCount++;}airT=0;}else airT+=dt;
            wasOnGround=wheel;
            for(int i=0;i<Solid.Length;i++)
            {
                Vector3 lever=q*Solid[i],point=p+lever;float d=Ground(point.x,point.z)-point.y;if(d<=0)continue;
                Vector3 vi=Vector3.Cross(ww,lever)+v;float sp=v.magnitude;
                if(sp>12||-vi.y>3||(i>=4&&sp>5)){Crash("機體撞擊地面（"+SolidNames[i]+"）");return;}
                float n=Clamp(120000*Mathf.Min(d,.5f)-15000*vi.y,0,5*mg);Vector3 force=Vector3.up*n,hv=new(vi.x,0,vi.z);
                float hs=hv.magnitude;if(hs>.01f)force+=hv*(-.6f*n*Mathf.Min(1,hs/.3f)/hs);fw+=force;torque+=Vector3.Cross(Solid[i],qi*force);
            }
            if(Obstacle!=null)foreach(var point in Obst){var hit=Obstacle(p+q*point);if(hit!=null){Crash("撞上"+hit);return;}}
            nz=nzAero;nzf+=(nzAero-nzf)*Mathf.Min(1,dt*20);
            if(nzf>6.8f||nzf< -3.5f){Crash($"過載（{nzf:0.0} G）機翼結構斷裂");return;}
            if(V>105){Crash("嚴重超速，機體解體");return;}
            vPrevY=v.y;fw+=q*fb;fw.y-=mg;v+=fw*(dt/mass);p+=v*dt;
            Vector3 gyro=new(w.y*w.z*(1285-2666),w.z*w.x*(1825-1285),w.x*w.y*(2666-1825));
            w+=new Vector3((torque.x-gyro.x)/1825,(torque.y-gyro.y)/2666,(torque.z-gyro.z)/1285)*dt;
            float ang=w.magnitude*dt;if(ang>1e-9f)q=(q*Quaternion.AngleAxis(ang*Mathf.Rad2Deg,w.normalized)).normalized;
            Attitude();
        }
        void Attitude(){Vector3 right=q*Vector3.right,up=q*Vector3.up,f=q*Vector3.back;bank=Mathf.Atan2(-right.y,up.y);hdg=Mathf.Atan2(f.x,-f.z);pitch=Mathf.Asin(Clamp(f.y,-1,1));}
    }
}
