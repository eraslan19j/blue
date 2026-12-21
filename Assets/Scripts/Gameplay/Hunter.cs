using Blue.Core;
using Blue.World;
using UnityEngine;

namespace Blue.Gameplay
{
    /// <summary>
    /// Avcı (hunter): oyuncuyu takip eder, sütunlardan kaçınır. Oyuncu dalış
    /// yaparak üzerinden geçerse avcı imha edilir; dokunursa oyun biter.
    /// </summary>
    public class Hunter : MonoBehaviour
    {
        public const float KillRadius = 1.25f;
        public const float HitRadius = 0.95f;

        public float BaseSpeed = 5.2f;

        GameManager _manager;
        Arena _arena;
        Transform _body;
        Renderer[] _renderers = new Renderer[0];

        float _spawnRemaining = 0.45f;

        public static Hunter Spawn(Transform parent, Arena arena, GameManager manager, Vector3 position)
        {
            Art.Init();

            var go = new GameObject("Hunter");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var hunter = go.AddComponent<Hunter>();
            hunter._manager = manager;
            hunter._arena = arena;

            // Gölge diski platform yüzeyinin (y≈0.06) biraz üstünde durmalı.
            var shadow = Art.SpawnPrimitive(
                PrimitiveType.Cylinder,
                "Shadow",
                go.transform,
                new Vector3(0f, 0.09f, 0f),
                new Vector3(1.4f, 0.01f, 1.4f),
                Art.ShadowMat);

            var body = Art.SpawnPrimitive(
                PrimitiveType.Capsule,
                "Body",
                go.transform,
                new Vector3(0f, 1.0f, 0f),
                new Vector3(1.25f, 1.25f, 1.25f),
                Art.HunterMat);
            hunter._body = body.transform;

            Art.SpawnPrimitive(
                PrimitiveType.Cube,
                "Visor",
                body.transform,
                new Vector3(0f, 0.28f, 0.36f),
                new Vector3(0.9f, 0.3f, 0.42f),
                Art.VisorMat);

            hunter._renderers = go.GetComponentsInChildren<Renderer>(true);
            return hunter;
        }

        void Update()
        {
            if (_manager == null || _manager.Player == null)
            {
                return;
            }

            float dt = Time.deltaTime;

            if (_spawnRemaining > 0f)
            {
                _spawnRemaining -= dt;
                float grow = 1f - Mathf.Clamp01(_spawnRemaining / 0.45f);
                transform.localScale = Vector3.one * Mathf.Lerp(0.05f, 1f, grow * (2f - grow));
            }

            if (!_manager.IsPlaying)
            {
                return;
            }

            Vector3 playerPosition = _manager.Player.transform.position;
            float distance = Arena.FlatDistance(transform.position, playerPosition);

            // Dalışla imha: temas kontrolünden önce.
            if (_manager.Player.IsDashing && distance < KillRadius)
            {
                _manager.OnHunterKilled(this);
                return;
            }

            if (distance < HitRadius && !_manager.Player.IsInvulnerable)
            {
                _manager.OnPlayerHit(this);
                return;
            }

            MoveToward(playerPosition, dt);
        }

        void MoveToward(Vector3 playerPosition, float dt)
        {
            float speed = Mathf.Min(BaseSpeed + _manager.Score * 0.015f, 8.5f);

            Vector3 toPlayer = playerPosition - transform.position;
            toPlayer.y = 0f;
            Vector3 desired = toPlayer.sqrMagnitude > 0.0001f
                ? toPlayer.normalized * speed
                : Vector3.zero;

            // Sütunlardan kaçınma itmesi.
            Vector3 avoidance = _arena != null ? _arena.Avoidance(transform.position, 1.7f) : Vector3.zero;
            Vector3 step = (desired + avoidance * speed * 1.6f) * dt;

            // Eksen ayrık hareket: sütun içine girmeyi engeller.
            TryStep(step);

            if (_arena != null)
            {
                Vector3 clamped = _arena.ClampInside(transform.position, 1.0f);
                clamped.y = 0f;
                Vector3 delta = clamped - transform.position;
                delta.y = 0f;
                transform.position += delta;
            }

            if (desired.sqrMagnitude > 0.0001f)
            {
                var targetRotation = Quaternion.LookRotation(desired.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    1f - Mathf.Exp(-9f * Time.deltaTime));
            }
        }

        void TryStep(Vector3 step)
        {
            if (_arena == null)
            {
                transform.position += step;
                return;
            }

            Vector3 candidate = transform.position + step;

            if (!_arena.IsBlocked(candidate, 0.55f))
            {
                transform.position = candidate;
                return;
            }

            // X ve Z ayrı ayrı dene; ikisi de tutmazsa bekle.
            var onlyX = transform.position + new Vector3(step.x, 0f, 0f);
            if (!_arena.IsBlocked(onlyX, 0.55f))
            {
                transform.position = onlyX;
                return;
            }

            var onlyZ = transform.position + new Vector3(0f, 0f, step.z);
            if (!_arena.IsBlocked(onlyZ, 0.55f))
            {
                transform.position = onlyZ;
            }
        }
    }
}
