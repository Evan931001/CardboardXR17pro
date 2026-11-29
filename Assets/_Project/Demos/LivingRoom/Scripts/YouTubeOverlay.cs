using System.Runtime.InteropServices;
using UnityEngine;

namespace CardboardXR.Demos.LivingRoom
{
    public static class YouTubeOverlay
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern void CardboardXR_OpenYouTube(string url);

        [DllImport("__Internal")]
        static extern void CardboardXR_CloseYouTube();
#endif

        public static void Open(string embedUrl)
        {
#if UNITY_IOS && !UNITY_EDITOR
            CardboardXR_OpenYouTube(embedUrl);
#else
            Application.OpenURL(embedUrl);
#endif
        }

        public static void Close()
        {
#if UNITY_IOS && !UNITY_EDITOR
            CardboardXR_CloseYouTube();
#endif
        }
    }
}
