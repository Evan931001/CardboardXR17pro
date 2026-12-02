using TMPro;
using UnityEngine;

namespace CardboardXR.Demos.Flight
{
    public sealed class FlightDemo : Demo
    {
        // Retained until the saved prototype scene is regenerated; the source session hides it.
        [SerializeField] Transform m_World;
        [SerializeField] Transform m_Cockpit;
        [SerializeField] Transform m_Propeller;
        [SerializeField] TMP_Text m_Hud;
        SourceFlightSession m_Session;

        public override void OnDemoEnter(CoreServices core)
        {
            m_Session = gameObject.AddComponent<SourceFlightSession>();
            m_Session.Enter(core);
        }

        public override void OnDemoExit(CoreServices core)
        {
            if (m_Session != null) m_Session.Exit();
        }
    }
}
