using UnityEngine;
using UnityEngine.InputSystem;
using static CardboardXR.Demos.Flight.SourceFlightPhysics;

namespace CardboardXR.Demos.Flight
{
    public sealed partial class SourceFlightSession
    {
        static readonly Color Panel = new(.03f,.05f,.08f,.86f);
        static readonly Color Accent = new(.56f,.81f,1);
        readonly System.Collections.Generic.Dictionary<(int,TextAnchor,Color),GUIStyle> textStyles=new();
        readonly System.Collections.Generic.List<Texture2D> uiTextures=new();
        Texture2D attitude;Color32[] attitudePixels;float attitudeTime=-1,verticalSpeed;
        Texture2D Solid(Color c){var tex=new Texture2D(1,1);tex.SetPixel(0,0,c);tex.Apply();uiTextures.Add(tex);return tex;}
        void EnsureSkin()
        {
            if(skin)return;
            skin=Instantiate(GUI.skin);skin.font=font;
            var button=new GUIStyle {font=font,fontSize=16,alignment=TextAnchor.MiddleCenter,wordWrap=true,padding=new RectOffset(6,6,3,3)};
            button.normal.background=Solid(new(.11f,.16f,.23f,.95f));button.normal.textColor=Color.white;
            button.hover.background=Solid(new(.2f,.35f,.52f));button.hover.textColor=Color.white;
            button.active.background=Solid(new(.19f,.47f,.77f));button.active.textColor=Color.white;skin.button=button;
        }
        bool Button(float x,float y,float w,string text)=>DrawButton(new Rect(x,y,w,34),text);
        void Text(Rect r,string text,int size=16,Color? color=null,TextAnchor align=TextAnchor.UpperLeft)
        {
            var key=(size,align,color??Color.white);
            if(!textStyles.TryGetValue(key,out var style)){style=new GUIStyle{font=font,fontSize=size,alignment=align,wordWrap=true};style.normal.textColor=key.Item3;textStyles.Add(key,style);}
            GUI.Label(r,text,style);
        }
        static void Fill(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        void OnGUI()
        {
            if(core==null)return;
            EnsureSkin();var oldSkin=GUI.skin;var oldMatrix=GUI.matrix;var enabled=GUI.enabled;
            GUI.skin=skin;GUI.color=GUI.contentColor=GUI.backgroundColor=Color.white;GUI.enabled=true;GUI.matrix=Matrix4x4.Scale(Vector3.one*(Screen.height/600f));
            try{DrawHud();}finally{GUI.skin=oldSkin;GUI.matrix=oldMatrix;GUI.enabled=enabled;GUI.color=Color.white;}
        }
        void DrawHud()
        {
            if(vr)return;
            if(!running){Menu();return;}
            bool blocked=paused||help||Model.crashed;
            GUI.enabled=!blocked;
            if(Button(12,10,95,"回大廳"))core.Demos.ExitToLobby();
            if(Button(Width-650,10,110,"自動駕駛"))apPanel=!apPanel;
            if(Button(Width-535,10,65,"VR")){if(!Pilot.on)Pilot.Auto(Model);SetVR(true);}
            if(Button(Width-465,10,110,"視角 "+new[]{"追尾","座艙","地面"}[camMode])){camMode=(camMode+1)%3;lookX=lookY=0;}
            if(Button(Width-350,10,80,"暫停"))TogglePause();
            if(Button(Width-265,10,80,"重來"))ResetFlight();
            if(Button(Width-180,10,80,"說明")){help=true;ClearControls();}
            if(Button(Width-95,10,85,muted?"開聲音":"靜音"))muted=!muted;
            Pfd(new(Width/2-160,55,320,188));
            Fill(new(12,55,240,185),Panel);
            float bearing=Mathf.Repeat(Mathf.Atan2(2500-Model.p.x,8500+Model.p.z)*Mathf.Rad2Deg,360);
            Text(new(22,65,225,175),$"油門 {Model.thr*100:0}%　轉速 {(Model.engineOut?0:700+2000*Model.thr):0}\n襟翼 {Model.flap*30:0}°　配平 {Model.trim*100:+0;-0;0}\n油量 {Model.fuel:0} L　G {Model.nzf:0.0}\n風 350°/{(weather==0?0:weather==1?6:17)} kt　輔助 {(Model.assist?"開":"關")}\nB {new Vector2(2500-Model.p.x,-8500-Model.p.z).magnitude/1000:0.0} km　方位 {bearing:000}°\n{Pilot.message}",15);
            if(apPanel)
            {
                Fill(new(Width-300,55,285,Pilot.hold?225:100),Panel);
                if(Button(Width-290,65,130,Pilot.hold?"解除保持":"保持"))ToggleHold();
                if(Button(Width-155,65,130,Pilot.on&&!Pilot.hold?"解除自動":"全自動 → B"))ToggleAuto();
                Text(new(Width-290,110,265,35),Pilot.message,14,Accent);
                if(Pilot.hold){Adjust("航向",145,ref Pilot.heading,10*Mathf.Deg2Rad,Mathf.Repeat(Pilot.heading*Mathf.Rad2Deg,360).ToString("000")+"°");Adjust("高度",185,ref Pilot.altitude,100/3.28084f,(Pilot.altitude*3.28084f).ToString("0")+" ft");Adjust("速度",225,ref Pilot.speed,5,Pilot.speed.ToString("0")+" kt");Pilot.altitude=Mathf.Max(50,Pilot.altitude);Pilot.speed=Clamp(Pilot.speed,55,140);}
            }
            if(Time.unscaledTime<noticeTime){Fill(new(Width/2-300,255,600,42),Panel);Text(new(Width/2-290,258,580,38),notice,16,null,TextAnchor.MiddleCenter);}
            float agl=Model.p.y-Model.Ground(Model.p.x,Model.p.z)-1.4f;
            string warning=Model.crashed?"":Model.stallWarn?"失速 STALL":Model.IAS>163?"超速 OVERSPEED":Model.engineOut?"燃油耗盡 引擎熄火":Model.flap>.05f&&Model.IAS>90?"襟翼超速":!Model.onGround&&agl*3.28084f<400&&Model.v.y*196.85f< -1200?"下降率過大 SINK RATE":"";
            Text(new(Width/2-200,300,400,38),warning,22,Color.yellow,TextAnchor.MiddleCenter);
            DrawControls();GUI.enabled=true;
            if(help)
            {
                Fill(new(0,0,Width,600),new(0,0,0,.6f));Fill(new(Width/2-310,40,620,520),Panel);
                Text(new(Width/2-280,60,560,36),"操作說明",27);
                Text(new(Width/2-280,110,560,390),"↑↓ 推／拉桿　←→ 副翼　A/D 方向舵\nW/S 或滾輪：油門　Shift 全開　Ctrl 慢車\nF/R 襟翼　Q/E 配平　空白鍵 煞車\nV 視角　H 輔助　Z 保持　X 全自動\nJ/L 航向　I/K 高度　U/O 速度\nP 暫停　M 靜音　N 重來　B VR　? 說明\n\n手機：左側油門、右側搖桿與方向舵可同時操作。\n座艙：在畫面中央拖曳環視；電腦按住滑鼠右鍵。\n起飛：襟翼 10°、油門全開、55 kt 輕拉桿。\n降落：約 65 kt 進場，接地前拉平。\nVR：單點回正，連點兩下離開。",17);
                if(Button(Width/2-100,510,200,"關閉"))help=false;
            }
            else if(paused||Model.crashed)
            {
                Fill(new(0,0,Width,600),new(0,0,0,.6f));Fill(new(Width/2-270,180,540,230),Panel);
                Text(new(Width/2-245,200,490,45),Model.crashed?"墜毀":"已暫停",27);
                Text(new(Width/2-245,255,490,60),Model.crashed?Model.crashMessage:"按繼續恢復飛行");
                if(Button(Width/2-245,345,230,Model.crashed?"重新開始":"繼續")){if(Model.crashed)ResetFlight();else TogglePause();}
                if(Button(Width/2+15,345,230,"回大廳"))core.Demos.ExitToLobby();
            }
        }
        void DrawControls()
        {
            Fill(ThrottleRect,Panel);Fill(new(22,ThrottleRect.yMax-Model.throttle*(ThrottleRect.height-4)-2,56,Model.throttle*(ThrottleRect.height-4)),new(.32f,.65f,.36f,.75f));Text(new(20,325,60,55),$"油門\n{Model.throttle*100:0}%",14,null,TextAnchor.MiddleCenter);
            Fill(StickRect,Panel);Text(new(StickRect.x,StickRect.y+8,StickRect.width,28),"操縱桿",14,null,TextAnchor.MiddleCenter);
            Fill(new(StickRect.center.x-1,StickRect.y+40,2,125),new(1,1,1,.18f));Fill(new(StickRect.x+10,StickRect.center.y,150,2),new(1,1,1,.18f));
            Fill(new(StickRect.center.x+stick.x*60-17,StickRect.center.y+stick.y*60-17,34,34),new(.47f,.71f,1,.8f));
            Fill(RudderRect,Panel);Text(RudderRect,"◀  方向舵  ▶",14,null,TextAnchor.MiddleCenter);Fill(new(RudderRect.center.x+yaw*65-4,RudderRect.y+3,8,34),new(.47f,.71f,1,.8f));
            if(Button(100,330,100,"襟翼 ▼"))Model.flapTarget=Mathf.Clamp01(Model.flapTarget+1/3f);
            if(Button(100,370,100,"襟翼 ▲"))Model.flapTarget=Mathf.Clamp01(Model.flapTarget-1/3f);
            bool up=DrawButton(new(100,410,100,34),"配平 ▲",true),down=DrawButton(new(100,450,100,34),"配平 ▼",true),stop=DrawButton(new(100,495,100,60),"煞車",true);
            if(Touchscreen.current==null){trimInput=up?1:down?-1:0;brake=stop?1:0;}
        }
        void Menu()
        {
            Fill(new(0,0,Width,600),new(.02f,.04f,.07f,.7f));Fill(new(Width/2-310,25,620,550),new(.07f,.10f,.15f,.97f));
            Text(new(Width/2-285,45,570,45),"擬真飛行模擬器",27);
            Text(new(Width/2-285,95,570,85),"單發螺旋槳小飛機（類 Cessna 172）。\n六自由度氣動力、失速、螺旋槳滑流、起落架、風與燃油消耗。\n目標：起飛，飛往北方約 10 公里外的 B 機場並平安降落。",16,Accent);
            if(Button(Width/2-280,195,270,airborne?"○ 跑道待命":"● 跑道待命"))airborne=false;
            if(Button(Width/2+10,195,270,airborne?"● 空中 3,000 ft":"○ 空中 3,000 ft"))airborne=true;
            for(int i=0;i<3;i++)if(Button(Width/2-280+i*190,245,180,(weather==i?"● ":"○ ")+new[]{"無風","微風 6 kt","強風＋亂流"}[i]))weather=i;
            if(Button(Width/2-280,295,560,"飛行輔助："+(assisted?"開（協調轉彎、機翼回正）":"關（純擬真）")))assisted=!assisted;
            GUI.backgroundColor=new(.3f,.6f,1);if(Button(Width/2-280,355,560,"開始飛行"))StartFlight(false);
            GUI.backgroundColor=new(.65f,.45f,.9f);if(Button(Width/2-280,405,560,"VR 乘客模式：全自動飛行"))StartFlight(true);GUI.backgroundColor=Color.white;
            Text(new(Width/2-280,455,560,50),"手機：左側油門、右側搖桿與方向舵。建議戴耳機。\n可切換追尾／座艙／地面視角，按「說明」查看全部操作。",15,Accent);
            if(Button(Width/2-100,520,200,"回大廳"))core.Demos.ExitToLobby();
        }
        void Adjust(string name,float y,ref float value,float amount,string formatted)
        {
            if(Button(Width-290,y,40,"−"))value-=amount;
            Text(new(Width-245,y,170,34),name+" "+formatted,15,null,TextAnchor.MiddleCenter);
            if(Button(Width-65,y,40,"＋"))value+=amount;
        }
        // Rasterize only the rotating attitude background. Text stays in unrotated GUI
        // coordinates, avoiding Unity GUIClip/RotateAroundPivot corruption on nested scaled groups.
        void UpdateAttitude()
        {
            if(attitude&&Time.unscaledTime<attitudeTime+.05f)return;
            attitudeTime=Time.unscaledTime;
            if(!attitude){attitude=new Texture2D(216,164,TextureFormat.RGBA32,false);attitude.filterMode=FilterMode.Bilinear;uiTextures.Add(attitude);attitudePixels=new Color32[216*164];}
            float bank=-Model.bank,cos=Mathf.Cos(bank),sin=Mathf.Sin(bank),offset=Model.pitch*Mathf.Rad2Deg*3.4f;
            Vector2 Rotate(Vector2 v)=>new(108+v.x*cos-v.y*sin,82+v.x*sin+v.y*cos);
            void Pixel(int x,int y,Color32 c){if(x>=0&&x<216&&y>=0&&y<164)attitudePixels[(163-y)*216+x]=c;}
            void Stroke(Vector2 a,Vector2 b,Color32 c,int thick=1){int n=Mathf.CeilToInt(Vector2.Distance(a,b));for(int i=0;i<=n;i++){var p=Vector2.Lerp(a,b,n==0?0:i/(float)n);for(int dx=0;dx<thick;dx++)for(int dy=0;dy<thick;dy++)Pixel(Mathf.RoundToInt(p.x)+dx,Mathf.RoundToInt(p.y)+dy,c);}}
            for(int y=0;y<164;y++)for(int x=0;x<216;x++){float plane=-(x-108)*sin+(y-82)*cos-offset;Pixel(x,y,Mathf.Abs(plane)<.7f?Color.white:plane<0?new Color(.23f,.47f,.78f):new Color(.48f,.35f,.20f));}
            for(int a=-40;a<=40;a+=5){if(a==0)continue;float y=offset-a*3.4f,w=a%10==0?34:14;Stroke(Rotate(new(-w,y)),Rotate(new(w,y)),Color.white);}
            foreach(int a in new[]{-60,-45,-30,-20,-10,0,10,20,30,45,60}){float r=a*Mathf.Deg2Rad,l=a%30==0?9:5;Stroke(new(108+Mathf.Sin(r)*74,82-Mathf.Cos(r)*74),new(108+Mathf.Sin(r)*(74-l),82-Mathf.Cos(r)*(74-l)),Color.white);}
            Stroke(Rotate(new(0,-73)),Rotate(new(-6,-62)),Color.yellow,2);Stroke(Rotate(new(0,-73)),Rotate(new(6,-62)),Color.yellow,2);
            Stroke(new(56,82),new(90,82),Color.yellow,3);Stroke(new(90,82),new(90,90),Color.yellow,3);Stroke(new(126,82),new(160,82),Color.yellow,3);Stroke(new(126,82),new(126,90),Color.yellow,3);Stroke(new(107,81),new(109,83),Color.yellow,2);
            if(Model.stallWarn){Stroke(new(0,0),new(215,0),Color.red,3);Stroke(new(0,161),new(215,161),Color.red,3);Stroke(new(0,0),new(0,163),Color.red,3);Stroke(new(213,0),new(213,163),Color.red,3);}
            attitude.SetPixels32(attitudePixels);attitude.Apply(false);
        }
        void Pfd(Rect bounds)
        {
            UpdateAttitude();float sx=bounds.width/340,sy=bounds.height/200;
            Rect Map(Rect r)=>new(bounds.x+r.x*sx,bounds.y+r.y*sy,r.width*sx,r.height*sy);
            void Box(Rect r,Color c)=>Fill(Map(r),c);
            void Txt(Rect r,string t,int size=10,Color? c=null,TextAnchor align=TextAnchor.MiddleCenter)=>Text(Map(r),t,Mathf.Max(8,Mathf.RoundToInt(size*sx)),c,align);
            Box(new(0,0,340,200),Panel);GUI.DrawTexture(Map(new(62,8,216,164)),attitude);
            float cos=Mathf.Cos(-Model.bank),sin=Mathf.Sin(-Model.bank),offset=Model.pitch*Mathf.Rad2Deg*3.4f;
            for(int a=-40;a<=40;a+=10){if(a==0)continue;for(int side=-1;side<=1;side+=2){float dx=side*47,dy=offset-a*3.4f,x=170+dx*cos-dy*sin,y=90+dx*sin+dy*cos;if(x>75&&x<265&&y>18&&y<161)Txt(new(x-12,y-8,24,16),Mathf.Abs(a).ToString(),10);}}
            Box(new(6,8,52,164),Panel);
            void Bar(float from,float to,float x,float w,Color c){float top=Clamp(90-(to-Model.IAS)*2.3f,8,172),bottom=Clamp(90-(from-Model.IAS)*2.3f,8,172);Box(new(x,top,w,bottom-top),c);}
            Bar(33,85,46,3,Color.white);Bar(44,129,49,3,Color.green);Bar(129,163,49,3,Color.yellow);Bar(163,400,46,6,Color.red);
            for(float v=Mathf.Max(0,Mathf.Floor((Model.IAS-45)/10)*10);v<Model.IAS+45;v+=10){float y=90-(v-Model.IAS)*2.3f;if(y<18||y>162)continue;Box(new(40,y,6,1),Color.white);if(v%20==0)Txt(new(10,y-8,30,16),v.ToString("0"),11);}
            Box(new(6,79,48,22),Color.black);Txt(new(6,79,48,22),Model.IAS.ToString("0"),16,Model.IAS>163?Color.red:Color.white);
            float alt=Model.p.y*3.28084f,agl=Mathf.Max(0,(Model.p.y-Model.Ground(Model.p.x,Model.p.z)-1.4f)*3.28084f);
            Box(new(282,8,52,164),Panel);
            for(float v=Mathf.Floor((alt-520)/100)*100;v<alt+520;v+=100){float y=90-(v-alt)*.16f;if(y<18||y>162)continue;Box(new(282,y,7,1),Color.white);if(v%200==0)Txt(new(289,y-8,42,16),v.ToString("0"),10,null,TextAnchor.MiddleRight);}
            if(agl<1200){float y=Clamp(90+agl*.16f,8,172);Box(new(282,y,4,172-y),new(.63f,.43f,.2f));}
            Box(new(286,79,48,22),Color.black);Txt(new(286,79,48,22),(Mathf.Round(alt/10)*10).ToString("0"),14);
            if(agl<2500)Txt(new(282,10,52,18),"RA "+agl.ToString("0"),10,Color.yellow);
            Txt(new(6,176,52,18),"GS "+(new Vector2(Model.v.x,Model.v.z).magnitude*1.943844f).ToString("0"),10,Accent);
            Txt(new(279,176,60,18),"VS "+(Mathf.Round(verticalSpeed/10)*10).ToString("+0;-0;0"),10,Accent);
            Box(new(62,176,216,22),Panel);float hdg=Mathf.Repeat(Model.hdg*Mathf.Rad2Deg,360);
            for(int k=-40;k<=40;k+=5){float hd=Mathf.Round(hdg/5)*5+k,x=170+(hd-hdg)*3,h=Mathf.Repeat(hd,360);if(x<74||x>266)continue;Box(new(x,176,1,h%10==0?8:4),Color.white);if(h%10==0)Txt(new(x-12,184,24,14),h==0?"N":h==90?"E":h==180?"S":h==270?"W":(h/10).ToString("0"),10);}
            Box(new(169,172,2,9),Color.yellow);
        }
    }
}
