using UnityEngine;

namespace CardboardXR.Demos.Flight
{
    public sealed partial class SourceFlightSession
    {
        AudioSource windSound,crashSound;AudioClip windClip,crashClip;AudioLowPassFilter engineFilter,windFilter;bool crashPlayed;
        AudioSource Sound(string name,float[] samples,int rate,bool loop,out AudioClip clip)
        {
            var source=new GameObject(name).AddComponent<AudioSource>();clip=AudioClip.Create(name,samples.Length,1,rate,false);clip.SetData(samples,0);source.clip=clip;source.loop=loop;if(loop)source.Play();return source;
        }
        void BuildAudio()
        {
            const int rate=22050;var propeller=new float[rate];var stall=new float[rate];var noise=new float[rate*2];var impact=new float[(int)(rate*1.4f)];uint seed=97531;
            for(int i=0;i<noise.Length;i++){seed^=seed<<13;seed^=seed>>17;seed^=seed<<5;noise[i]=seed/(float)uint.MaxValue*2-1;}
            for(int i=0;i<rate;i++){float t=i/(float)rate;propeller[i]=.6f*(2*Mathf.Repeat(t*30,1)-1)+.35f*Mathf.Sign(Mathf.Sin(t*2*Mathf.PI*15));stall[i]=Mathf.Sign(Mathf.Sin(t*2*Mathf.PI*790));}
            for(int i=0;i<impact.Length;i++)impact[i]=noise[i]*Mathf.Exp(-i/(float)rate*4.68f);
            engine=Sound("Flight engine",propeller,rate,true,out engineClip);alarm=Sound("Stall alarm",stall,rate,true,out alarmClip);
            windSound=Sound("Flight airflow",noise,rate,true,out windClip);crashSound=Sound("Flight impact",impact,rate,false,out crashClip);
            engineFilter=engine.gameObject.AddComponent<AudioLowPassFilter>();engineFilter.cutoffFrequency=600;
            windFilter=windSound.gameObject.AddComponent<AudioLowPassFilter>();windFilter.cutoffFrequency=500;windSound.gameObject.AddComponent<AudioHighPassFilter>().cutoffFrequency=150;
            crashSound.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency=400;crashSound.volume=.49f;
        }
        void UpdateAudio(float dt)
        {
            bool silent=muted||!running||paused||help;engine.mute=alarm.mute=windSound.mute=crashSound.mute=silent;
            float rpm=Model.engineOut||Model.crashed?0:700+2000*Model.thr;
            engine.pitch=Mathf.Max(.01f,rpm/900);engineFilter.cutoffFrequency=350+rpm*.35f;
            engine.volume=Mathf.Lerp(engine.volume,rpm>0?(.07f+.11f*Model.thr)*.7f:0,Mathf.Min(1,dt*12));
            windSound.volume=Mathf.Lerp(windSound.volume,Model.crashed?0:Mathf.Min(.2f,Model.V/250)*.56f,Mathf.Min(1,dt*10));windFilter.cutoffFrequency=250+Model.V*10;
            alarm.volume=Model.stallWarn&&!Model.crashed&&Mathf.Sin(Time.unscaledTime*Mathf.PI*12)>-.2f?.042f:0;
            if(Model.crashed&&!crashPlayed){crashPlayed=true;crashSound.Play();}if(!Model.crashed)crashPlayed=false;
        }
        void DisposeAudio()
        {
            foreach(var source in new[]{engine,alarm,windSound,crashSound})if(source)Destroy(source.gameObject);
            foreach(var clip in new[]{engineClip,alarmClip,windClip,crashClip})if(clip)Destroy(clip);
        }
    }
}
