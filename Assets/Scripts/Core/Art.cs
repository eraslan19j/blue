using UnityEngine;

namespace Blue.Core
{
    /// <summary>
    /// Projenin tüm görsel dili burada: renk paleti, çalışma zamanında üretilen
    /// materyaller ve ilkel (primitive) nesne yardımcıları.
    /// Depoda hiçbir hazır model, doku ya da materyal dosyası yoktur; bu yüzden
    /// derleme çıktısı küçük ve tamamen tekrarlanabilirdir.
    /// </summary>
    public static class Art
    {
        // ---- Palet ----------------------------------------------------------
        public static readonly Color Background = new Color(0.016f, 0.024f, 0.055f, 1f);
        public static readonly Color FloorColor = new Color(0.055f, 0.085f, 0.16f, 1f);
        public static readonly Color PlatformColor = new Color(0.085f, 0.20f, 0.38f, 1f);
        public static readonly Color FenceColor = new Color(0.12f, 0.42f, 0.75f, 1f);
        public static readonly Color PillarColor = new Color(0.14f, 0.20f, 0.34f, 1f);
        public static readonly Color PillarCapColor = new Color(0.30f, 0.72f, 1.00f, 1f);
        public static readonly Color PlayerColor = new Color(0.30f, 0.85f, 1.00f, 1f);
        public static readonly Color VisorColor = new Color(0.01f, 0.04f, 0.09f, 1f);
        public static readonly Color ShardColor = new Color(0.65f, 0.97f, 1.00f, 1f);
        public static readonly Color HunterColor = new Color(1.00f, 0.24f, 0.36f, 1f);
        public static readonly Color ShadowColor = new Color(0.020f, 0.030f, 0.070f, 1f);

        // ---- Materyaller ----------------------------------------------------
        public static Material FloorMat { get; private set; }
        public static Material PlatformMat { get; private set; }
        public static Material FenceMat { get; private set; }
        public static Material PillarMat { get; private set; }
        public static Material PillarCapMat { get; private set; }
        public static Material PlayerMat { get; private set; }
        public static Material VisorMat { get; private set; }
        public static Material ShardMat { get; private set; }
        public static Material HunterMat { get; private set; }
        public static Material ShadowMat { get; private set; }

        static Shader _shader;
        static bool _initialized;

        /// <summary>Materyalleri bir kez üretir. Birden fazla çağrı güvenlidir.</summary>
        public static void Init()
        {
            if (_initialized)
            {
                return;
            }

            _shader = Shader.Find("Blue/FlatLit");
            if (_shader == null)
            {
                Debug.LogWarning("[Blue] 'Blue/FlatLit' bulunamadı, 'Standard' shader'ına düşülüyor.");
                _shader = Shader.Find("Standard");
            }
            if (_shader == null)
            {
                // Son çare: her zaman mevcut olan gömülü shader.
                Debug.LogWarning("[Blue] 'Standard' da bulunamadı, gömülü shader kullanılacak.");
                _shader = Shader.Find("Hidden/Internal-Colored");
            }

            FloorMat = Make(FloorColor);
            PlatformMat = Make(PlatformColor);
            FenceMat = Make(FenceColor);
            PillarMat = Make(PillarColor);
            PillarCapMat = Make(PillarCapColor);
            PlayerMat = Make(PlayerColor);
            VisorMat = Make(VisorColor);
            ShardMat = Make(ShardColor);
            HunterMat = Make(HunterColor);
            ShadowMat = Make(ShadowColor);

            _initialized = true;
        }

        public static Material Make(Color color)
        {
            var material = new Material(_shader);
            material.name = "Blue_" + ColorUtility.ToHtmlStringRGB(color);
            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
            else if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            return material;
        }

        /// <summary>
        /// Bir ilkel nesne üretir, ebeveyne bağlar ve materyalini atar.
        /// <paramref name="keepCollider"/> false ise çarpıştırıcı kaldırılır
        /// (dekoratif parçalar oyunu fiziksel olarak etkilemez).
        /// </summary>
        public static GameObject SpawnPrimitive(
            PrimitiveType type,
            string name,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale,
            Material material,
            bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;

            if (!keepCollider)
            {
                var collider = go.GetComponent<Collider>();
                if (collider != null)
                {
                    Object.Destroy(collider);
                }
            }

            var transform = go.transform;
            transform.SetParent(parent, false);
            transform.localPosition = localPosition;
            transform.localScale = localScale;

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                if (material != null)
                {
                    renderer.sharedMaterial = material;
                }
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            return go;
        }
    }
}
