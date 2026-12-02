using NUnit.Framework;
using UnityEngine;
namespace CardboardXR.Demos.Flight.Tests
{
    public class SourceFlightParityTests
    {
        // Expected values computed by executing the supplied HTML's actual FS/AP closures
        // with Tools/check-flight-reference.mjs; these are not snapshots of the C# port.
        [TestCase(false,-25.537142f,31.395522f,831.834625f)]
        [TestCase(true,0f,943.307312f,235.001507f)]
        public void TenSecondsMatchesOriginalHtml(bool air,float x,float y,float z)
        {
            var s=new SourceFlightPhysics();s.Reset(air);
            if(!air){s.brake=0;s.throttle=1;s.flapTarget=1/3f;}
            for(int i=0;i<1200;i++)s.Step(1/120f);
            Assert.That(s.crashed,Is.False,s.crashMessage);
            Assert.That(Vector3.Distance(s.p,new Vector3(x,y,z)),Is.LessThan(.15f));
        }
        [Test] public void AutomaticTakeoffMatchesOriginalHtml()
        {
            var s=new SourceFlightPhysics();s.Reset(false);var ap=new SourceFlightPilot();ap.Auto(s);
            for(int i=0;i<7200;i++){if(i%4==3)ap.Step(s,1/30f);s.Step(1/120f);}
            Assert.That(s.crashed,Is.False,s.crashMessage);Assert.That(ap.phase,Is.EqualTo("climb"));
            Assert.That(Vector3.Distance(s.p,new Vector3(-10.455333f,133.192781f,-874.211676f)),Is.LessThan(2f));
        }
        [Test] public void ReflectionPreservesAircraftViewAxes()
        {
            var q=Quaternion.AngleAxis(35,new Vector3(1,2,3).normalized);
            foreach(var v in new[]{Vector3.right,Vector3.up,Vector3.back})
                Assert.That(Vector3.Distance(SourceFlightPhysics.Render(q*v),SourceFlightPhysics.Render(q)*SourceFlightPhysics.Render(v)),Is.LessThan(.0001f));
        }
        [Test] public void CompleteRouteMatchesOriginalAndStopsOnDestinationRunway()
        {
            var s=new SourceFlightPhysics();s.Reset(false);var ap=new SourceFlightPilot();ap.Auto(s);
            for(int i=0;i<120*900&&!s.crashed&&!ap.done;i++){if(i%4==3)ap.Step(s,1/30f);s.Step(1/120f);}
            Assert.That(s.crashed,Is.False,s.crashMessage);Assert.That(ap.done,Is.True,ap.phase);
            Assert.That(s.touchdownCount,Is.GreaterThan(0));
            Assert.That(Vector3.Distance(s.p,new Vector3(2499.760908f,31.395026f,-8871.843580f)),Is.LessThan(5f));
            Assert.That(s.v.magnitude,Is.LessThan(1.1f));
        }
        [Test] public void AirportsMatchSourceElevation()
        {Assert.That(SourceFlightWorld.Ground(0,905),Is.EqualTo(30));Assert.That(SourceFlightWorld.Ground(2500,-9500),Is.EqualTo(30));}
        [Test] public void RestartClearsFuelExhaustionAndCrash()
        {
            var s=new SourceFlightPhysics();s.Reset(true);s.fuel=0;s.Step(1/120f);s.Crash("test");
            Assert.That(s.engineOut,Is.True);s.Reset(false);
            Assert.That(s.engineOut||s.crashed||s.stallWarn,Is.False);Assert.That(s.fuel,Is.EqualTo(120));
        }
        [Test] public void ObstacleStopsSimulationWithNamedCrash()
        {
            var s=new SourceFlightPhysics();s.Reset(true);s.Obstacle=_=>"機庫";s.Step(1/120f);
            Assert.That(s.crashed,Is.True);Assert.That(s.crashMessage,Is.EqualTo("撞上機庫"));
            var atImpact=s.p;s.Step(1/120f);Assert.That(s.p,Is.EqualTo(atImpact));
        }
    }
}
