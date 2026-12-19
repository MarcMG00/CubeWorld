using UnityEngine;

namespace CubeWorld.Core
{
    /// <summary>
    /// Arranque automático: al pulsar Play en CUALQUIER escena, si no hay un GameRoot,
    /// se crea uno. Por eso no hace falta montar nada a mano en el editor de Unity.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
#if UNITY_2023_1_OR_NEWER
            var existing = Object.FindFirstObjectByType<GameRoot>();
#else
            var existing = Object.FindObjectOfType<GameRoot>();
#endif
            if (existing != null) return;
            new GameObject("CubeWorld (GameRoot)").AddComponent<GameRoot>();
        }
    }
}
