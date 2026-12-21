using Blue.Core;
using Blue.Gameplay;
using UnityEngine;

namespace Blue.Core
{
    /// <summary>
    /// Sahneye tamamen kodla giriş noktası. Boş bir sahneyle bile oyun
    /// çalışır: kamera, ışık, arena ve oyun yöneticisi burada kurulur.
    /// </summary>
    public static class ArenaBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            // Editörde tekrarlı play oturumlarında artıkları temizle.
            var existing = Object.FindFirstObjectByType<GameManager>();
            if (existing != null)
            {
                return;
            }

            Art.Init();
            GameManager.Create();
        }
    }
}
