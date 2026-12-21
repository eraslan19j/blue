using Blue.Core;
using Blue.Gameplay;
using Blue.World;
using UnityEngine;

namespace Blue.Gameplay
{
    /// <summary>
    /// Toplanabilir parça (shard). Konumu Arena.RandomOpenPoint ile seçilir,
    /// oyuncuya yaklaşınca toplanır.
    /// </summary>
    public class Shard : MonoBehaviour
    {
        public const float PickupRadius = 1.15f;

        GameManager _manager;
        float _phase;
        float _baseY;

        public static Shard Spawn(Transform parent, Arena arena, GameManager manager, Vector3 position)
        {
            Art.Init();

            var go = new GameObject("Shard");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var shard = go.AddComponent<Shard>();
            shard._manager = manager;
            shard._phase = Random.value * Mathf.PI * 2f;
            shard._baseY = position.y;

            Art.SpawnPrimitive(
                PrimitiveType.Cube,
                "Gem",
                go.transform,
                Vector3.zero,
                new Vector3(0.45f, 0.45f, 0.45f),
                Art.ShardMat);

            // İç parlak çekirdek.
            Art.SpawnPrimitive(
                PrimitiveType.Cube,
                "Core",
                go.transform,
                Vector3.zero,
                new Vector3(0.22f, 0.22f, 0.22f),
                Art.PillarCapMat);

            return shard;
        }

        void Update()
        {
            if (_manager == null)
            {
                return;
            }

            float t = Time.time + _phase;
            transform.rotation = Quaternion.Euler(t * 55f, t * 130f, 0f);

            Vector3 position = transform.position;
            position.y = _baseY + Mathf.Sin(t * 2.6f) * 0.16f;
            transform.position = position;

            if (!_manager.IsPlaying || _manager.Player == null)
            {
                return;
            }

            Vector3 playerPosition = _manager.Player.transform.position;
            float dy = Mathf.Abs(playerPosition.y - _baseY);
            if (dy < 1.6f && Arena.FlatDistance(transform.position, playerPosition) < PickupRadius)
            {
                _manager.OnShardCollected(this);
            }
        }
    }
}
