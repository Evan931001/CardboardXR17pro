using UnityEngine;
using UnityEngine.UI;

namespace CardboardXR.Demos.Flight
{
    public sealed partial class SourceFlightSession
    {
        Canvas cockpitCanvas,messageCanvas;
        RawImage cockpitAttitude;
        Text cockpitSpeed,cockpitAltitude,cockpitGs,cockpitVs,cockpitRa,cockpitMessage;
        readonly Text[] cockpitSpeedTicks=new Text[10],cockpitAltTicks=new Text[12],cockpitHeadingTicks=new Text[17],cockpitPitchTicks=new Text[16];
        readonly RectTransform[] cockpitBars=new RectTransform[4];
        static RectTransform RectNode(string name,Transform parent,Rect bounds)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new(0,1);r.anchoredPosition=new(bounds.x,-bounds.y);r.sizeDelta=bounds.size;return r;
        }
        Text HudText(Transform parent,Rect bounds,int size,Color color)
        {
            var t=RectNode("Instrument text",parent,bounds).gameObject.AddComponent<Text>();t.font=font;t.fontSize=size;t.color=color;t.alignment=TextAnchor.MiddleCenter;t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;t.raycastTarget=false;return t;
        }
        static Image HudBox(Transform parent,Rect bounds,Color color)
        {var t=RectNode("Instrument surface",parent,bounds).gameObject.AddComponent<Image>();t.color=color;t.raycastTarget=false;return t;}
        Canvas CockpitCanvas(string name,Vector2 size,Vector3 position,float scale,float tilt)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Canvas));var r=go.GetComponent<RectTransform>();r.SetParent(world.Aircraft,false);r.sizeDelta=size;r.localScale=Vector3.one*scale;r.localPosition=position;r.localRotation=Quaternion.Euler(tilt,0,0);
            var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;return canvas;
        }
        void BuildCockpitHud()
        {
            cockpitCanvas=CockpitCanvas("VR cockpit instruments",new(340,200),new(0,.46f,.95f),.4f/340,.38f*Mathf.Rad2Deg);
            var root=cockpitCanvas.transform;HudBox(root,new(0,0,340,200),Panel);
            cockpitAttitude=RectNode("Attitude",root,new(62,8,216,164)).gameObject.AddComponent<RawImage>();cockpitAttitude.raycastTarget=false;
            for(int i=0;i<16;i++)cockpitPitchTicks[i]=HudText(root,new(0,0,24,16),10,Color.white);
            HudBox(root,new(6,8,52,164),Panel);HudBox(root,new(282,8,52,164),Panel);HudBox(root,new(62,176,216,22),Panel);
            for(int i=0;i<4;i++)cockpitBars[i]=HudBox(root,new(0,0,3,1),new[]{Color.white,Color.green,Color.yellow,Color.red}[i]).rectTransform;
            for(int i=0;i<10;i++)cockpitSpeedTicks[i]=HudText(root,new(10,0,30,16),11,Color.white);
            for(int i=0;i<12;i++)cockpitAltTicks[i]=HudText(root,new(287,0,45,16),10,Color.white);
            for(int i=0;i<17;i++)cockpitHeadingTicks[i]=HudText(root,new(0,180,24,18),10,Color.white);
            HudBox(root,new(6,79,48,22),Color.black);HudBox(root,new(286,79,48,22),Color.black);
            cockpitSpeed=HudText(root,new(6,79,48,22),16,Color.white);cockpitAltitude=HudText(root,new(286,79,48,22),14,Color.white);
            cockpitGs=HudText(root,new(3,176,58,18),10,Accent);cockpitVs=HudText(root,new(279,176,60,18),10,Accent);cockpitRa=HudText(root,new(282,10,52,18),10,Color.yellow);HudBox(root,new(169,172,2,9),Color.yellow);
            messageCanvas=CockpitCanvas("VR flight messages",new(1400,350),new(0,.85f,2.4f),.001f,0);
            HudBox(messageCanvas.transform,new(0,0,1400,350),new Color(.03f,.05f,.08f,.7f));
            cockpitMessage=HudText(messageCanvas.transform,new(25,10,1350,330),52,Accent);cockpitMessage.horizontalOverflow=HorizontalWrapMode.Wrap;
            cockpitCanvas.gameObject.SetActive(false);messageCanvas.gameObject.SetActive(false);
        }
        void UpdateCockpitHud()
        {
            if(!cockpitCanvas)return;
            cockpitCanvas.gameObject.SetActive(vr);messageCanvas.gameObject.SetActive(vr);if(!vr)return;
            UpdateAttitude();cockpitAttitude.texture=attitude;
            float alt=Model.p.y*3.28084f,agl=Mathf.Max(0,(Model.p.y-Model.Ground(Model.p.x,Model.p.z)-1.4f)*3.28084f);
            cockpitSpeed.text=Model.IAS.ToString("0");cockpitAltitude.text=(Mathf.Round(alt/10)*10).ToString("0");cockpitRa.text=agl<2500?"RA "+agl.ToString("0"):"";
            cockpitGs.text="GS "+(new Vector2(Model.v.x,Model.v.z).magnitude*1.943844f).ToString("0");cockpitVs.text="VS "+(Mathf.Round(verticalSpeed/10)*10).ToString("+0;-0;0");
            for(int i=0;i<10;i++){float v=Mathf.Max(0,Mathf.Floor((Model.IAS-45)/10)*10)+i*10,y=90-(v-Model.IAS)*2.3f;var t=cockpitSpeedTicks[i];t.gameObject.SetActive(y>18&&y<162&&v%20==0);t.text=v.ToString("0");t.rectTransform.anchoredPosition=new(10,8-y);}
            for(int i=0;i<12;i++){float v=Mathf.Floor((alt-520)/100)*100+i*100,y=90-(v-alt)*.16f;var t=cockpitAltTicks[i];t.gameObject.SetActive(y>18&&y<162&&v%200==0);t.text=v.ToString("0");t.rectTransform.anchoredPosition=new(287,8-y);}
            float[] lo={33,44,129,163},hi={85,129,163,400};for(int i=0;i<4;i++){float top=Mathf.Clamp(90-(hi[i]-Model.IAS)*2.3f,8,172),bottom=Mathf.Clamp(90-(lo[i]-Model.IAS)*2.3f,8,172);cockpitBars[i].anchoredPosition=new(i==0||i==3?46:49,-top);cockpitBars[i].sizeDelta=new(i==3?6:3,bottom-top);}
            float hdg=Mathf.Repeat(Model.hdg*Mathf.Rad2Deg,360);for(int i=0;i<17;i++){float hd=Mathf.Round(hdg/5)*5-40+i*5,x=170+(hd-hdg)*3,h=Mathf.Repeat(hd,360);var t=cockpitHeadingTicks[i];t.gameObject.SetActive(x>74&&x<266&&h%10==0);t.text=h==0?"N":h==90?"E":h==180?"S":h==270?"W":(h/10).ToString("0");t.rectTransform.anchoredPosition=new(x-12,-180);}
            float cos=Mathf.Cos(-Model.bank),sin=Mathf.Sin(-Model.bank),offset=Model.pitch*Mathf.Rad2Deg*3.4f;int index=0;
            for(int a=-40;a<=40;a+=10){if(a==0)continue;for(int side=-1;side<=1;side+=2){float dx=side*47,dy=offset-a*3.4f,x=170+dx*cos-dy*sin,y=90+dx*sin+dy*cos;var t=cockpitPitchTicks[index++];t.gameObject.SetActive(x>75&&x<265&&y>18&&y<161);t.text=Mathf.Abs(a).ToString();t.rectTransform.anchoredPosition=new(x-12,8-y);}}
            cockpitMessage.text=Model.crashed?"墜毀："+Model.crashMessage+"\n連點兩下離開 VR":paused?"已暫停；連點兩下離開 VR":Pilot.message+(Time.unscaledTime<noticeTime?"\n"+notice:"")+(Model.stallWarn?"\n失速 STALL":"");
        }
    }
}
