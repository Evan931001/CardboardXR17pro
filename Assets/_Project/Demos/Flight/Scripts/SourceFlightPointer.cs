using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CardboardXR.Demos.Flight
{
    public sealed partial class SourceFlightSession
    {
        // IMGUI is presentation only: this project uses Input System exclusively, so
        // its player does not receive legacy GUI.Button mouse/touch events.
        readonly Dictionary<int,Vector2> touchStarts=new();
        readonly List<(Vector2 start,Vector2 end)> taps=new();
        Vector2? mouseStart;
        Vector2 GuiPoint(Vector2 screen)=>new(screen.x*600/Screen.height,(Screen.height-screen.y)*600/Screen.height);
        void ReadPointerClicks()
        {
            taps.Clear();
            if(Touchscreen.current!=null)foreach(var touch in Touchscreen.current.touches)
            {
                int id=touch.touchId.ReadValue();var p=GuiPoint(touch.position.ReadValue());
                if(touch.press.wasPressedThisFrame)touchStarts[id]=p;
                if(touch.press.wasReleasedThisFrame){if(touchStarts.TryGetValue(id,out var start)&&touch.phase.ReadValue()!=UnityEngine.InputSystem.TouchPhase.Canceled)taps.Add((start,p));touchStarts.Remove(id);}
            }
            var mouse=Mouse.current;if(mouse==null)return;var point=GuiPoint(mouse.position.ReadValue());
            if(mouse.leftButton.wasPressedThisFrame)mouseStart=point;
            if(mouse.leftButton.wasReleasedThisFrame){if(mouseStart.HasValue)taps.Add((mouseStart.Value,point));mouseStart=null;}
        }
        bool ConsumeTap(Rect rect)
        {
            for(int i=0;i<taps.Count;i++)if(rect.Contains(taps[i].start)&&rect.Contains(taps[i].end))
            {taps.RemoveAt(i);return true;}return false;
        }
        bool PointerHeld(Rect rect)
        {
            if(Touchscreen.current!=null)foreach(var touch in Touchscreen.current.touches)
                if(touch.press.isPressed&&rect.Contains(GuiPoint(touch.position.ReadValue())))return true;
            return Mouse.current!=null&&Mouse.current.leftButton.isPressed&&rect.Contains(GuiPoint(Mouse.current.position.ReadValue()));
        }
        bool DrawButton(Rect rect,string text,bool repeat=false)
        {
            bool held=GUI.enabled&&PointerHeld(rect);
            Color color=held?new(.19f,.47f,.77f):new(.11f,.16f,.23f,.95f);
            color*=GUI.backgroundColor;Fill(rect,color);
            Text(rect,text,16,GUI.enabled?Color.white:Color.gray,TextAnchor.MiddleCenter);
            return GUI.enabled&&(repeat?held:Event.current.type==EventType.Repaint&&ConsumeTap(rect));
        }
    }
}
