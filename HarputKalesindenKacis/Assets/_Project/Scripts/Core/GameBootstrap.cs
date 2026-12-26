using UnityEngine;

namespace HarputEscape
{
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureManagers()
        {
            if (Object.FindAnyObjectByType<AudioManager>() == null)
            {
                var audioGo = new GameObject("AudioManager");
                audioGo.AddComponent<AudioManager>();
            }
            if (Object.FindAnyObjectByType<GameManager>() == null)
            {
                var gmGo = new GameObject("GameManager");
                gmGo.AddComponent<GameManager>();
            }
            if (Object.FindAnyObjectByType<HudController>() == null)
            {
                var hudGo = new GameObject("HudController");
                hudGo.AddComponent<HudController>();
            }
        }
    }
}
