using System;
using CardboardXR.Demos.Video;
using UnityEngine;

namespace CardboardXR.Demos.LivingRoom
{
    // The flat television surface. Its material is copied at runtime so changing the video texture
    // never changes the scene asset. A gaze click on the screen opens or closes the controls.
    public class MediaScreen : MonoBehaviour
    {
        [SerializeField] MeshRenderer m_Renderer;
        Material m_Material;

        public event Action Clicked;

        void Awake()
        {
            m_Material = new Material(m_Renderer.sharedMaterial) { name = "Living Room Video" };
            m_Renderer.sharedMaterial = m_Material;
            var relay = GetComponent<ClickRelay>() ?? gameObject.AddComponent<ClickRelay>();
            relay.Clicked += OnClicked;
        }

        void OnClicked() => Clicked?.Invoke();

        public void Show(Texture texture)
        {
            m_Material.mainTexture = texture;
            m_Material.color = texture == null ? new Color(0.015f, 0.02f, 0.03f) : Color.white;
        }

        void OnDestroy()
        {
            if (m_Material != null)
                Destroy(m_Material);
        }
    }
}
