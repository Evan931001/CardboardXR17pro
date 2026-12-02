using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace CardboardXR.Demos.Flight.Tests
{
    public class SourceFlightRuntimeTests
    {
        [UnitySetUp] public IEnumerator EnterRuntime() { PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView);PlayModeWindow.SetCustomRenderingResolution(1280,720,"Flight review");yield return new EnterPlayMode(); }
        [UnityTearDown] public IEnumerator LeaveRuntime() { yield return new ExitPlayMode(); }
        [UnityTest] public IEnumerator ProductionCameraViews()
        {
            SceneManager.sceneLoaded += SuppressLobby;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Core.unity",new LoadSceneParameters(LoadSceneMode.Single));
            SceneManager.sceneLoaded -= SuppressLobby;
            for(int i=0;i<120;i++)yield return null;
            var core=Object.FindAnyObjectByType<CoreServices>();Assert.That(core,Is.Not.Null);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Demos/Flight/Flight.unity",new LoadSceneParameters(LoadSceneMode.Additive));
            SceneManager.SetActiveScene(SceneManager.GetSceneByPath("Assets/_Project/Demos/Flight/Flight.unity"));
            Object.FindAnyObjectByType<FlightDemo>().OnDemoEnter(core);
            for(int i=0;i<240;i++){yield return null;if(Object.FindAnyObjectByType<SourceFlightSession>())break;}
            var session=Object.FindAnyObjectByType<SourceFlightSession>();Assert.That(session,Is.Not.Null);
            for(int i=0;i<5;i++)yield return null;
            var camera=GameObject.Find("Flight production camera").GetComponent<Camera>();
            var folder=Path.Combine(Application.dataPath,"../outputs/flight-source-review");Directory.CreateDirectory(folder);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"menu-ui.png"));
            for(int i=0;i<15;i++)yield return null;
            Assert.That(Resources.Load<Font>("NotoSansCJKtc-Regular"),Is.Not.Null);
            // Use the same new-input-system events as an iPhone. Do not bypass the menu.
            var menuTouch=InputSystem.AddDevice<Touchscreen>();
            Vector2 startPosition=new(Screen.width/2,Screen.height-372*Screen.height/600f);
            InputSystem.QueueStateEvent(menuTouch,new TouchState{touchId=41,position=startPosition,phase=UnityEngine.InputSystem.TouchPhase.Began});
            for(int i=0;i<3;i++)yield return null;
            InputSystem.QueueStateEvent(menuTouch,new TouchState{touchId=41,position=startPosition,phase=UnityEngine.InputSystem.TouchPhase.Ended});
            for(int i=0;i<5;i++)yield return null;
            Assert.That((bool)typeof(SourceFlightSession).GetField("running",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(session),Is.True,"Start button must work with Input System only");
            Vector2 pausePosition=new(Screen.width-310*Screen.height/600f,Screen.height-27*Screen.height/600f);
            InputSystem.QueueStateEvent(menuTouch,new TouchState{touchId=42,position=pausePosition,phase=UnityEngine.InputSystem.TouchPhase.Began});for(int i=0;i<3;i++)yield return null;
            InputSystem.QueueStateEvent(menuTouch,new TouchState{touchId=42,position=pausePosition,phase=UnityEngine.InputSystem.TouchPhase.Ended});for(int i=0;i<3;i++)yield return null;
            Assert.That((bool)typeof(SourceFlightSession).GetField("paused",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(session),Is.True,"Pause must respond to touch");
            Vector2 resumePosition=new(Screen.width/2-130*Screen.height/600f,Screen.height-362*Screen.height/600f);
            InputSystem.QueueStateEvent(menuTouch,new TouchState{touchId=43,position=resumePosition,phase=UnityEngine.InputSystem.TouchPhase.Began});for(int i=0;i<3;i++)yield return null;
            InputSystem.QueueStateEvent(menuTouch,new TouchState{touchId=43,position=resumePosition,phase=UnityEngine.InputSystem.TouchPhase.Ended});for(int i=0;i<3;i++)yield return null;
            Assert.That((bool)typeof(SourceFlightSession).GetField("paused",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(session),Is.False,"Resume must not remain blocked by paused UI");
            InputSystem.RemoveDevice(menuTouch);
            for(int mode=0;mode<3;mode++)
            {
                typeof(SourceFlightSession).GetField("camMode",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(session,mode);
                for(int i=0;i<30;i++)yield return null;
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,$"game-ui-{mode}.png"));
                for(int i=0;i<15;i++)yield return null;
                var texture=new RenderTexture(1280,720,24);var image=new Texture2D(1280,720,TextureFormat.RGB24,false);var previous=RenderTexture.active;
                camera.targetTexture=texture;camera.Render();RenderTexture.active=texture;image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(Path.Combine(folder,$"production-camera-{mode}.png"),image.EncodeToPNG());
                camera.targetTexture=null;RenderTexture.active=previous;Object.Destroy(texture);Object.Destroy(image);
                if(mode==1){var expected=SourceFlightPhysics.Render(session.Model.p)+SourceFlightPhysics.Render(session.Model.q)*new Vector3(0,.58f,.55f);Assert.That(Vector3.Distance(camera.transform.position,expected),Is.LessThan(.001f));}
            }
            session.enabled=false;
            CheckMultitouch(session);
            // Run the actual scene's terrain, obstacles and default 6 kt wind, not a flat test world.
            session.ResetFlight();session.Pilot.Auto(session.Model);
            for(int i=0;i<120*1000&&!session.Model.crashed&&!session.Pilot.done;i++)
            {if(i%4==3)session.Pilot.Step(session.Model,1/30f);session.Model.Step(1/120f);}
            Assert.That(session.Model.crashed,Is.False,session.Model.crashMessage);
            Assert.That(session.Pilot.done,Is.True,session.Pilot.phase);
            Assert.That(Mathf.Abs(session.Model.p.x-2500),Is.LessThan(22.5f));
            // The camera-relative world mapping must put the cockpit at the tracked head.
            session.ResetFlight();typeof(CardboardXR.Stereo.StereoRig).GetField("m_ScreenSizeOverride",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(core.Rig,new Vector2(2622,1206)/460*.0254f);Invoke(session,"SetVR",true);Invoke(session,"UpdateCockpitHud");Invoke(session,"LateUpdate");
            var world=Object.FindAnyObjectByType<SourceFlightWorld>();world.Animate(session.Model,0,true);
            Vector3 eye=SourceFlightPhysics.Render(session.Model.p)+SourceFlightPhysics.Render(session.Model.q)*new Vector3(0,.58f,.55f);
            Assert.That(Vector3.Distance(world.transform.TransformPoint(eye),core.Head.position),Is.LessThan(.005f));
            Assert.That(GameObject.Find("VR cockpit instruments").activeInHierarchy,Is.True);Assert.That(world.Body.gameObject.activeSelf,Is.False);Assert.That(world.Cowl.gameObject.activeSelf,Is.True);
            camera.transform.SetPositionAndRotation(core.Head.position,core.Head.rotation);camera.fieldOfView=72;
            var cockpitTarget=new RenderTexture(1280,720,24);var cockpitImage=new Texture2D(1280,720,TextureFormat.RGB24,false);var oldTarget=RenderTexture.active;
            camera.targetTexture=cockpitTarget;camera.Render();RenderTexture.active=cockpitTarget;cockpitImage.ReadPixels(new Rect(0,0,1280,720),0,0);cockpitImage.Apply();File.WriteAllBytes(Path.Combine(folder,"vr-cockpit.png"),cockpitImage.EncodeToPNG());
            camera.targetTexture=null;RenderTexture.active=oldTarget;Object.Destroy(cockpitTarget);Object.Destroy(cockpitImage);
            for(int i=0;i<5;i++)yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"vr-stereo.png"));for(int i=0;i<10;i++)yield return null;
            Invoke(session,"SetVR",false);
            session.Exit();
            yield return null;
            Assert.That(GameObject.Find("Source flight world"),Is.Null);
            Assert.That(GameObject.Find("Flight production camera"),Is.Null);
        }
        static void Invoke(SourceFlightSession session,string name,params object[] args)=>typeof(SourceFlightSession).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(session,args);
        static void CheckMultitouch(SourceFlightSession session)
        {
            var device=InputSystem.AddDevice<Touchscreen>();
            void Touch(int id,float x,float y,UnityEngine.InputSystem.TouchPhase phase)
            {InputSystem.QueueStateEvent(device,new TouchState{touchId=id,position=new Vector2(x*Screen.height/600f,Screen.height-y*Screen.height/600f),phase=phase});}
            try
            {
                float width=Screen.width*600f/Screen.height;
                Touch(1,45,380,UnityEngine.InputSystem.TouchPhase.Began);
                Touch(2,width-90,500,UnityEngine.InputSystem.TouchPhase.Began);
                Touch(3,width-70,570,UnityEngine.InputSystem.TouchPhase.Began);
                InputSystem.Update();Invoke(session,"ReadInput",1/60f);
                Assert.That(session.Model.throttle,Is.GreaterThan(.7f));
                Assert.That(session.Model.elevator,Is.GreaterThan(.2f));
                Assert.That(session.Model.aileron,Is.GreaterThan(.2f));
                Assert.That(session.Model.rudder,Is.GreaterThan(.5f));
                for(int id=1;id<=3;id++)Touch(id,45,380,UnityEngine.InputSystem.TouchPhase.Ended);
                InputSystem.Update();Invoke(session,"ReadInput",1/60f);
                Assert.That(session.Model.elevator,Is.Zero);Assert.That(session.Model.aileron,Is.Zero);Assert.That(session.Model.rudder,Is.Zero);
                session.Pilot.Auto(session.Model);
                Touch(4,width-70,520,UnityEngine.InputSystem.TouchPhase.Began);InputSystem.Update();Invoke(session,"ReadInput",1/60f);
                Assert.That(session.Pilot.on,Is.False,"Manual stick must take over from autopilot");
                Invoke(session,"OnApplicationFocus",false);
                Assert.That((int)typeof(SourceFlightSession).GetField("stickId",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(session),Is.EqualTo(-1));
            }
            finally{InputSystem.RemoveDevice(device);}
        }
        static void SuppressLobby(Scene scene,LoadSceneMode mode)
        {
            var core=Object.FindAnyObjectByType<CoreServices>();if(core!=null)core.Demos.enabled=false;
        }
    }
}
