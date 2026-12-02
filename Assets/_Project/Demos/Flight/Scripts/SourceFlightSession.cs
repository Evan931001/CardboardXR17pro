using UnityEngine;
using UnityEngine.InputSystem;
using static CardboardXR.Demos.Flight.SourceFlightPhysics;
namespace CardboardXR.Demos.Flight
{
    public sealed partial class SourceFlightSession : MonoBehaviour
    {
        public readonly SourceFlightPhysics Model=new();
        public readonly SourceFlightPilot Pilot=new();
        CoreServices core;SourceFlightWorld world;Camera view;Font font;GUISkin skin;
        AudioListener listener;AudioListener[] previousListeners;Canvas viewerCanvas;bool viewerCanvasEnabled;bool goalDone;Vector3 keyboardAxes;
        bool running,paused,help,apPanel,airborne,assisted=true,vr,oldMono,oldRig,muted;
        int weather=1,camMode,landCount;float acc,apAcc,lookX,lookY,spotTime,lastTap=-10,previousFar;
        Vector3 chase,spot;Quaternion chaseQ,headOrigin;
        Vector2 stick;float yaw,brake,trimInput;int stickId=-1,rudderId=-1,throttleId=-1,lookId=-1;Vector2 lookLast;
        string notice="";float noticeTime;AudioSource engine,alarm;AudioClip engineClip,alarmClip;
        float Width=>Screen.width*600f/Screen.height;
        Rect StickRect=>new(Width-205,380,170,170);
        Rect RudderRect=>new(Width-205,555,170,40);
        Rect ThrottleRect=>new(20,315,60,265);
        public void Enter(CoreServices services)
        {
            core=services;oldMono=core.Rig.IsMono;oldRig=core.Rig.enabled;previousFar=core.Rig.FarClip;
            foreach(var root in gameObject.scene.GetRootGameObjects())if(root!=gameObject)root.SetActive(false);
            world=new GameObject("Source flight world").AddComponent<SourceFlightWorld>();world.Build();
            viewerCanvas=GameObject.Find("Viewer Setup UI")?.GetComponent<Canvas>();if(viewerCanvas){viewerCanvasEnabled=viewerCanvas.enabled;viewerCanvas.enabled=false;}
            previousListeners=System.Array.FindAll(FindObjectsByType<AudioListener>(FindObjectsSortMode.None),l=>l.enabled);foreach(var l in previousListeners)l.enabled=false;
            Model.Ground=SourceFlightWorld.Ground;Model.Obstacle=world.Collision;Model.Wind=Wind;
            view=new GameObject("Flight production camera").AddComponent<Camera>();view.cullingMask&=~((1<<CardboardXR.Stereo.StereoRig.CompositorLayer)|(1<<CardboardXR.Stereo.StereoRig.RightEyeOnlyLayer));view.nearClipPlane=.3f;view.farClipPlane=80000;view.fieldOfView=66;view.backgroundColor=new(.49f,.70f,.90f);view.clearFlags=CameraClearFlags.SolidColor;
            listener=view.gameObject.AddComponent<AudioListener>();core.Rig.enabled=false;ResetFlight();BuildAudio();font=Resources.Load<Font>("NotoSansCJKtc-Regular");BuildCockpitHud();
        }
        public void Exit(){if(core==null)return;if(viewerCanvas)viewerCanvas.enabled=viewerCanvasEnabled;core.Rig.FarClip=previousFar;core.Rig.SetMono(oldMono);core.Rig.enabled=oldRig;core=null;if(world)Destroy(world.gameObject);if(view)Destroy(view.gameObject);DisposeAudio();if(skin)Destroy(skin);foreach(var tex in uiTextures)if(tex)Destroy(tex);if(previousListeners!=null)foreach(var l in previousListeners)if(l)l.enabled=true;}
        void OnDestroy()=>Exit();
        public void ResetFlight(){Pilot.done=false;Pilot.Off(Model);Model.Reset(airborne);Model.assist=assisted;acc=apAcc=0;landCount=0;goalDone=false;ClearControls();lookX=lookY=0;chase=Render(Model.p+new Vector3(0,6,20));chaseQ=Quaternion.identity;paused=false;Notice(airborne?"空中 3,000 ft":"跑道待命：放一格襟翼、油門全開，55 kt 輕拉桿");}
        void StartFlight(bool passenger){ResetFlight();running=true;if(passenger){Pilot.Auto(Model);SetVR(true);}}
        void SetVR(bool value){taps.Clear();ClearControls();vr=value;camMode=value?1:0;headOrigin=core.Head.rotation;lookX=lookY=0;view.enabled=!value;world.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);if(value){core.Rig.FarClip=80000;core.Rig.SetMono(false);core.Rig.enabled=true;}else core.Rig.enabled=false;}
        void Notice(string text){notice=text;noticeTime=Time.unscaledTime+5;}
        Vector3 Wind(Vector3 p,float t){float agl=Mathf.Max(0,p.y-SourceFlightWorld.Ground(p.x,p.z)),speed=weather==0?0:weather==1?3.1f:8.5f,dir=350*Mathf.Deg2Rad;float sp=speed*(.45f+.55f*Mathf.Clamp01(agl/120));Vector3 result=new(-Mathf.Sin(dir)*sp,0,Mathf.Cos(dir)*sp);if(weather==2){float k=.35f+.65f*Clamp(1-agl/2500,.3f,1);result+=k*new Vector3(2.2f*Mathf.Sin(t*.7f+1)+1.4f*Mathf.Sin(t*1.9f)+.8f*Mathf.Sin(t*4.1f+2),1.8f*Mathf.Sin(t*.55f)+1.1f*Mathf.Sin(t*1.7f+4)+.6f*Mathf.Sin(t*3.3f),2.2f*Mathf.Sin(t*.63f+3)+1.4f*Mathf.Sin(t*2.1f+1)+.8f*Mathf.Sin(t*3.7f));}return result;}
        void Update()
        {
            if(core==null)return;float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);ReadPointerClicks();ReadInput(dt);
            if(running&&!paused&&!help&&!Model.crashed){acc+=dt;while(acc>=1/120f){apAcc+=1/120f;if(apAcc>=1/30f){Pilot.Step(Model,apAcc);apAcc=0;}Model.Step(1/120f);acc-=1/120f;}}
            if(Model.touchdownCount>landCount){landCount=Model.touchdownCount;float runway=Mathf.Abs(Model.p.x)<22.5f&&Mathf.Abs(Model.p.z)<1000?0:Mathf.Abs(Model.p.x-2500)<22.5f&&Mathf.Abs(Model.p.z+9500)<1000?2500:float.NaN;Notice($"接地 {Model.touchdownSink*196.85f:0} fpm · {Model.IAS:0} kt · "+(Model.touchdownSink<.8f?"完美著陸 ★★★":Model.touchdownSink<1.6f?"漂亮 ★★":Model.touchdownSink<2.6f?"穩定 ★":"重著陸")+(float.IsNaN(runway)?"（不在跑道上）":$"\n偏離中線 {Mathf.Abs(Model.p.x-runway):0.0} m（{(runway==0?"A":"B")} 機場）"));}
            if(!goalDone&&landCount>0&&Model.onGround&&Model.v.magnitude<1.5f/1.943844f&&Mathf.Abs(Model.p.x-2500)<22.5f&&Mathf.Abs(Model.p.z+9500)<1000){goalDone=true;Notice("成功降落 B 機場！可按重來再飛一次");}
            if(vr)view.transform.position=core.Head.position;
            verticalSpeed=Mathf.Lerp(verticalSpeed,Model.v.y*196.85f,Mathf.Min(1,dt*3));
            UpdateCockpitHud();world.Animate(Model,paused||!running?0:dt,camMode==1);UpdateAudio(dt);
        }
        void LateUpdate()
        {
            if(core==null)return;float dt=Time.unscaledDeltaTime;Vector3 pos;Quaternion rot;var rq=Render(Model.q);var rp=Render(Model.p);
            if(camMode==1){pos=rp+rq*new Vector3(0,.58f,.55f);rot=rq*Quaternion.Euler(-lookY,lookX,0);if(vr)rot*=Quaternion.Inverse(headOrigin)*core.Head.rotation;}
            else if(camMode==0){chaseQ=Quaternion.Slerp(chaseQ,rq,1-Mathf.Exp(-3*dt));chase=Vector3.Lerp(chase,rp+chaseQ*new Vector3(0,2.6f,-12.5f),1-Mathf.Exp(-9*dt));chase.y=Mathf.Max(chase.y,SourceFlightWorld.Ground(chase.x,-chase.z)+2.5f);pos=chase;rot=Quaternion.LookRotation(rp+rq*Vector3.forward*14+Vector3.up-pos);}
            else{spotTime-=dt;if(Vector3.Distance(spot,rp)>1600||spotTime<=0){Vector3 vel=new(Model.v.x,0,-Model.v.z);if(vel.magnitude<5)vel=rq*Vector3.forward;vel.Normalize();spot=rp+vel*(Model.onGround?140:500)+new Vector3(vel.z,0,-vel.x)*90;spot.y=SourceFlightWorld.Ground(spot.x,-spot.z)+3;spotTime=60;}pos=spot;rot=Quaternion.LookRotation(rp-pos);view.fieldOfView=Clamp(2*Mathf.Atan(10/Mathf.Max(Vector3.Distance(pos,rp),20))*Mathf.Rad2Deg*1.8f,6,65);}
            world.PositionSky(pos,rot);
            if(vr){Quaternion map=core.Head.rotation*Quaternion.Inverse(rot);world.transform.SetPositionAndRotation(core.Head.position-map*pos,map);}
            else{world.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);view.transform.SetPositionAndRotation(pos,rot);if(camMode!=2)view.fieldOfView=camMode==1?72:66;}
        }
        void ClearControls(){stick=Vector2.zero;keyboardAxes=Vector3.zero;yaw=brake=trimInput=0;stickId=rudderId=throttleId=lookId=-1;}
        void TogglePause(){paused=!paused;ClearControls();}
        void ReadInput(float dt)
        {
            var k=Keyboard.current;
            if(k!=null&&running){if(k.nKey.wasPressedThisFrame)ResetFlight();if(k.pKey.wasPressedThisFrame)TogglePause();if(k.slashKey.wasPressedThisFrame){help=!help;ClearControls();}if(k.mKey.wasPressedThisFrame)muted=!muted;}
            ReadTouches();
            if(!running||paused||help||Model.crashed){ClearControls();return;}
            Vector3 target=Vector3.zero;
            if(k!=null)
            {
                if(k.vKey.wasPressedThisFrame){camMode=(camMode+1)%3;lookX=lookY=0;}
                if(k.bKey.wasPressedThisFrame){if(!vr&&!Pilot.on)Pilot.Auto(Model);SetVR(!vr);}
                if(k.hKey.wasPressedThisFrame)Model.assist=!Model.assist;
                if(k.xKey.wasPressedThisFrame)ToggleAuto();if(k.zKey.wasPressedThisFrame)ToggleHold();
                if(k.fKey.wasPressedThisFrame)Model.flapTarget=Mathf.Clamp01(Model.flapTarget+1/3f);if(k.rKey.wasPressedThisFrame)Model.flapTarget=Mathf.Clamp01(Model.flapTarget-1/3f);
                target=new((k.downArrowKey.isPressed?1:0)-(k.upArrowKey.isPressed?1:0),(k.rightArrowKey.isPressed?1:0)-(k.leftArrowKey.isPressed?1:0),(k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0));
                if(!Pilot.on){Model.throttle=Mathf.Clamp01(Model.throttle+((k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0))*dt*.35f);if(k.leftShiftKey.isPressed||k.rightShiftKey.isPressed)Model.throttle=1;if(k.leftCtrlKey.isPressed||k.rightCtrlKey.isPressed)Model.throttle=0;Model.trim=Clamp(Model.trim+((k.eKey.isPressed?1:0)-(k.qKey.isPressed?1:0))*dt*.25f,-1,1);}
                if(Pilot.hold){Pilot.heading+=((k.lKey.isPressed?1:0)-(k.jKey.isPressed?1:0))*dt*10*Mathf.Deg2Rad;Pilot.altitude+=((k.iKey.isPressed?1:0)-(k.kKey.isPressed?1:0))*dt*100/3.28084f;Pilot.speed+=((k.oKey.isPressed?1:0)-(k.uKey.isPressed?1:0))*dt*5;}
            }
            if(target.sqrMagnitude>0||Mathf.Abs(stick.x)>.35f||Mathf.Abs(stick.y)>.35f||Mathf.Abs(yaw)>.35f)Pilot.Off(Model);
            if(Mouse.current!=null&&Mouse.current.leftButton.isPressed&&ThrottleRect.Contains(GuiPoint(Mouse.current.position.ReadValue())))Pilot.Off(Model);
            if(Pilot.on)return;
            for(int i=0;i<3;i++)keyboardAxes[i]=Mathf.MoveTowards(keyboardAxes[i],target[i],dt*(target[i]==0?3.5f:i==2?3:1.4f));
            Model.elevator=Clamp(keyboardAxes.x*.9f+stick.y,-1,1);Model.aileron=Clamp(keyboardAxes.y*.9f+stick.x,-1,1);Model.rudder=Clamp(keyboardAxes.z+yaw,-1,1);
            if(Pilot.done&&Model.throttle>.15f)Pilot.done=false;
            Model.brake=Pilot.done?1:Mathf.Max(brake,k?.spaceKey.isPressed==true?1:0);Model.trim=Clamp(Model.trim+trimInput*dt*.25f,-1,1);
            if(Mouse.current!=null){var mp=GuiPoint(Mouse.current.position.ReadValue());if(Mouse.current.leftButton.isPressed&&ThrottleRect.Contains(mp)){Model.throttle=Mathf.Clamp01((ThrottleRect.yMax-mp.y)/ThrottleRect.height);}
                Model.throttle=Mathf.Clamp01(Model.throttle+Mouse.current.scroll.y.ReadValue()*.0005f);if(camMode==1&&Mouse.current.rightButton.isPressed){var delta=Mouse.current.delta.ReadValue();lookX=Clamp(lookX+delta.x*.15f,-149,149);lookY=Clamp(lookY+delta.y*.15f,-52,69);}}
        }
        void ToggleAuto(){if(Pilot.on&&!Pilot.hold)Pilot.Off(Model);else Pilot.Auto(Model);}
        void ToggleHold(){if(Pilot.hold)Pilot.Off(Model);else if(!Pilot.Hold(Model))Notice("請先起飛再用保持，或選全自動起飛");}
        void OnApplicationFocus(bool focus){if(!focus){touchStarts.Clear();taps.Clear();mouseStart=null;ClearControls();paused=true;}}
        void ReadTouches()
        {
            if(Touchscreen.current==null)return;
            brake=trimInput=0;
            foreach(var touch in Touchscreen.current.touches){int id=touch.touchId.ReadValue();Vector2 p=touch.position.ReadValue();p=new(p.x/Screen.height*600,(Screen.height-p.y)/Screen.height*600);
                if(touch.press.wasPressedThisFrame){if(vr){if(Time.unscaledTime-lastTap<.38f)SetVR(false);else headOrigin=core.Head.rotation;lastTap=Time.unscaledTime;continue;}if(!running||paused||help||Model.crashed)continue;if(StickRect.Contains(p)&&stickId<0)stickId=id;else if(RudderRect.Contains(p)&&rudderId<0)rudderId=id;else if(ThrottleRect.Contains(p)&&throttleId<0)throttleId=id;else if(camMode==1&&p.y>180&&p.x>220&&p.x<Width-230){lookId=id;lookLast=p;}}
                if(touch.press.isPressed){if(!paused&&!help&&running&&!Model.crashed){if(new Rect(100,495,100,60).Contains(p))brake=1;if(new Rect(100,410,100,34).Contains(p))trimInput=1;if(new Rect(100,450,100,34).Contains(p))trimInput=-1;}if(!running||paused||help||Model.crashed)continue;if(id==stickId)stick=Vector2.ClampMagnitude((p-StickRect.center)/85,1);if(id==rudderId)yaw=Clamp((p.x-RudderRect.center.x)/65,-1,1);if(id==throttleId){Pilot.Off(Model);Model.throttle=Mathf.Clamp01((ThrottleRect.yMax-p.y)/ThrottleRect.height);}if(id==lookId){lookX=Clamp(lookX+(p.x-lookLast.x)*.3f,-149,149);lookY=Clamp(lookY-(p.y-lookLast.y)*.24f,-52,69);lookLast=p;}}
                if(touch.press.wasReleasedThisFrame||touch.phase.ReadValue()==UnityEngine.InputSystem.TouchPhase.Canceled){if(id==stickId){stickId=-1;stick=Vector2.zero;}if(id==rudderId){rudderId=-1;yaw=0;}if(id==throttleId)throttleId=-1;if(id==lookId)lookId=-1;}}
        }
    }
}
