using System.Collections.Generic;
using Blue.Core;
using UnityEngine;

namespace Blue.World
{
    /// <summary>
    /// Arena tamamen kodla kurulur: zemin, çevre çiti, sütunlar ve yardımcı
    /// sorgular (çarpışma, sınır, rastgele konum). Sahnede elle yerleştirilmiş
    /// hiçbir nesne yoktur.
    /// </summary>
    public class Arena : MonoBehaviour
    {
        public const float ShardHeight = 1.05f;

        static readonly float[] RingAngles = { 0f, 60f, 120f, 180f, 240f, 300f };
        static readonly float[] InnerAngles = { 45f, 135f, 225f, 315f };

        public float Radius { get; private set; } = 15f;
        public Vector3[] PillarCenters { get; private set; } = new Vector3[0];
        public float[] PillarRadii { get; private set; } = new float[0];

        public static Arena Build(Transform parent)
        {
            Art.Init();

            var go = new GameObject("Arena");
            go.transform.SetParent(parent, false);

            var arena = go.AddComponent<Arena>();
            arena.CreateGeometry();
            return arena;
        }

        void CreateGeometry()
        {
            var root = transform;

            // Yürünebilir zemin (kutu çarpıştırıcı: en sağlam seçenek).
            Art.SpawnPrimitive(
                PrimitiveType.Cube,
                "Floor",
                root,
                new Vector3(0f, -0.3f, 0f),
                new Vector3(Radius * 2f + 12f, 0.6f, Radius * 2f + 12f),
                Art.FloorMat,
                true);

            // Dairesel platform görüntüsü (çarpıştırıcı yok, zemin taşıyor).
            Art.SpawnPrimitive(
                PrimitiveType.Cylinder,
                "Platform",
                root,
                new Vector3(0f, 0.02f, 0f),
                new Vector3(Radius * 2f, 0.04f, Radius * 2f),
                Art.PlatformMat);

            // Çevre çiti: görsel sınır. Gerçek sınır PlayerController içinde
            // yarıçap kontrolüyle uygulanır, bu yüzden çarpıştırıcı gerekmez.
            const int fenceCount = 72;
            for (int i = 0; i < fenceCount; i++)
            {
                float angle = i / (float)fenceCount * Mathf.PI * 2f;
                float height = i % 6 == 0 ? 2.6f : 1.1f;
                var position = new Vector3(Mathf.Cos(angle) * Radius, height * 0.5f, Mathf.Sin(angle) * Radius);
                var piece = Art.SpawnPrimitive(
                    PrimitiveType.Cube,
                    "Fence",
                    root,
                    position,
                    new Vector3(0.3f, height, 1.15f),
                    Art.FenceMat);
                piece.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
            }

            // Sütunlar: dış halka + iç halka. Simetrik ve deterministik.
            var centers = new List<Vector3>();
            var radii = new List<float>();
            var heights = new List<float>();

            CollectPillarLayout(RingAngles, 8.6f, 1.15f, 3.4f, centers, radii, heights);
            CollectPillarLayout(InnerAngles, 4.4f, 0.85f, 2.3f, centers, radii, heights);

            for (int i = 0; i < centers.Count; i++)
            {
                float radius = radii[i];
                float height = heights[i];
                Art.SpawnPrimitive(
                    PrimitiveType.Cylinder,
                    "Pillar" + i,
                    root,
                    new Vector3(centers[i].x, height * 0.5f, centers[i].z),
                    new Vector3(radius * 2f, height * 0.5f, radius * 2f),
                    Art.PillarMat,
                    true);

                Art.SpawnPrimitive(
                    PrimitiveType.Cylinder,
                    "PillarCap" + i,
                    root,
                    new Vector3(centers[i].x, height - 0.07f, centers[i].z),
                    new Vector3(radius * 2.35f, 0.07f, radius * 2.35f),
                    Art.PillarCapMat);
            }

            PillarCenters = centers.ToArray();
            PillarRadii = radii.ToArray();
        }

        static void CollectPillarLayout(
            float[] angles,
            float ringRadius,
            float pillarRadius,
            float height,
            List<Vector3> centers,
            List<float> radii,
            List<float> heights)
        {
            for (int i = 0; i < angles.Length; i++)
            {
                float radians = angles[i] * Mathf.Deg2Rad;
                centers.Add(new Vector3(Mathf.Cos(radians) * ringRadius, 0f, Mathf.Sin(radians) * ringRadius));
                radii.Add(pillarRadius);
                heights.Add(height);
            }
        }

        /// <summary>Verilen noktanın bir sütunun içinde/çok yakınında olup olmadığı.</summary>
        public bool IsBlocked(Vector3 position, float clearance)
        {
            for (int i = 0; i < PillarCenters.Length; i++)
            {
                if (FlatDistance(position, PillarCenters[i]) < PillarRadii[i] + clearance)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Sütunlardan dışa doğru iten basit bir kaçınma vektörü üretir.</summary>
        public Vector3 Avoidance(Vector3 position, float margin)
        {
            Vector3 push = Vector3.zero;

            for (int i = 0; i < PillarCenters.Length; i++)
            {
                Vector3 offset = new Vector3(position.x - PillarCenters[i].x, 0f, position.z - PillarCenters[i].z);
                float distance = offset.magnitude;
                float limit = PillarRadii[i] + margin;

                if (distance > 0.0001f && distance < limit)
                {
                    push += offset / distance * ((limit - distance) / limit);
                }
            }

            return push;
        }

        /// <summary>Nesneyi arena yarıçapının içinde tutar (XZ düzleminde).</summary>
        public Vector3 ClampInside(Vector3 position, float margin)
        {
            float limit = Mathf.Max(0.5f, Radius - margin);
            var flat = new Vector2(position.x, position.z);

            if (flat.sqrMagnitude <= limit * limit)
            {
                return position;
            }

            flat = flat.normalized * limit;
            return new Vector3(flat.x, position.y, flat.y);
        }

        /// <summary>
        /// Oyuncudan uzak, sütunlarla çakışmayan rastgele bir toplanabilir konumu.
        /// Uygun nokta bulunamazsa en uzak adayı döndürür.
        /// </summary>
        public Vector3 RandomOpenPoint(Vector3 avoidPoint, float avoidDistance)
        {
            Vector3 best = new Vector3(0f, ShardHeight, 0f);
            float bestDistance = -1f;

            for (int attempt = 0; attempt < 90; attempt++)
            {
                float angle = Random.value * Mathf.PI * 2f;
                float distance = Mathf.Sqrt(Random.value) * (Radius - 2.5f);
                var candidate = new Vector3(Mathf.Cos(angle) * distance, ShardHeight, Mathf.Sin(angle) * distance);

                if (IsBlocked(candidate, 1.1f))
                {
                    continue;
                }

                float fromPlayer = FlatDistance(candidate, avoidPoint);
                if (fromPlayer > bestDistance)
                {
                    bestDistance = fromPlayer;
                    best = candidate;
                }

                if (fromPlayer >= avoidDistance)
                {
                    return candidate;
                }
            }

            return best;
        }

        /// <summary>Arenanın kenarına yakın rastgele bir konum (avcı doğuşu).</summary>
        public Vector3 RandomEdgePoint()
        {
            float angle = Random.value * Mathf.PI * 2f;
            float distance = Radius - 1.8f;
            return new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
        }

        public static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
