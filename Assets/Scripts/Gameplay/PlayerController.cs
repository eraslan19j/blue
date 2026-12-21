using Blue.Core;
using Blue.World;
using UnityEngine;

namespace Blue.Gameplay
{
    /// <summary>
    /// Oyuncu: CharacterController tabanlı hareket, dalış (dokunulmazlık) ve
    /// arenaya sabitleme. Klavye girişleri doğrudan KeyCode ile okunur, böylece
    /// proje Input Manager eksen ayarlarına bağımlı olmaz.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public const float BodyScale = 1.15f;

        public float MoveSpeed = 7.5f;
        public float DashSpeed = 22f;
        public float DashDuration = 0.16f;
        public float DashCooldown = 1.1f;
        public float Gravity = 26f;

        public float DashCharge => DashCooldown <= 0.0001f ? 1f : Mathf.Clamp01(1f - _dashCooldownRemaining / DashCooldown);
        public bool IsDashing => _dashRemaining > 0f;
        public bool IsInvulnerable => _invulnerableRemaining > 0f || IsDashing;

        CharacterController _controller;
        GameManager _manager;
        Arena _arena;
        Transform _body;
        Renderer[] _renderers = new Renderer[0];

        Vector3 _velocity;
        Vector3 _facing = Vector3.forward;
        Vector3 _dashDirection = Vector3.forward;
        float _verticalSpeed;
        float _dashRemaining;
        float _dashCooldownRemaining;
        float _invulnerableRemaining;
        float _visualPulse = 1f;

        public static PlayerController Spawn(Transform parent, Arena arena, GameManager manager, Vector3 position)
        {
            Art.Init();

            var go = new GameObject("Player");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var controller = go.AddComponent<CharacterController>();
            controller.height = 1.6f;
            controller.radius = 0.42f;
            controller.center = new Vector3(0f, 0.8f, 0f);
            controller.slopeLimit = 50f;
            controller.stepOffset = 0.35f;
            controller.skinWidth = 0.03f;
            controller.minMoveDistance = 0f;

            var player = go.AddComponent<PlayerController>();
            player._controller = controller;
            player._arena = arena;
            player._manager = manager;

            // Gölge diski platform yüzeyinin (y≈0.06) biraz üstünde durmalı.
            var shadow = Art.SpawnPrimitive(
                PrimitiveType.Cylinder,
                "Shadow",
                go.transform,
                new Vector3(0f, 0.09f, 0f),
                new Vector3(1.5f, 0.01f, 1.5f),
                Art.ShadowMat);

            var body = Art.SpawnPrimitive(
                PrimitiveType.Sphere,
                "Body",
                go.transform,
                new Vector3(0f, 0.8f, 0f),
                Vector3.one * BodyScale,
                Art.PlayerMat);
            player._body = body.transform;

            Art.SpawnPrimitive(
                PrimitiveType.Cube,
                "Visor",
                body.transform,
                new Vector3(0f, 0.16f, 0.72f),
                new Vector3(0.95f, 0.34f, 0.5f),
                Art.VisorMat);

            player._renderers = go.GetComponentsInChildren<Renderer>(true);
            return player;
        }

        void Update()
        {
            if (_manager == null)
            {
                return;
            }

            float dt = Time.deltaTime;

            if (_manager.Phase != GamePhase.Paused)
            {
                _dashRemaining = Mathf.Max(0f, _dashRemaining - dt);
                _dashCooldownRemaining = Mathf.Max(0f, _dashCooldownRemaining - dt);
                _invulnerableRemaining = Mathf.Max(0f, _invulnerableRemaining - dt);
            }

            Vector3 wish = Vector3.zero;
            if (_manager.IsPlaying)
            {
                wish = ReadMoveInput();
                TryStartDash(wish);
            }

            MoveHorizontal(wish, dt);
            MoveVertical(dt);
            ClampToArena();
            UpdateVisuals(dt);
        }

        static Vector3 ReadMoveInput()
        {
            float x = 0f;
            float z = 0f;

            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
            {
                x -= 1f;
            }
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
            {
                x += 1f;
            }
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
            {
                z -= 1f;
            }
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
            {
                z += 1f;
            }

            var wish = new Vector3(x, 0f, z);
            if (wish.sqrMagnitude > 1f)
            {
                wish.Normalize();
            }
            return wish;
        }

        void TryStartDash(Vector3 wish)
        {
            if (!Input.GetKeyDown(KeyCode.Space) || IsDashing || _dashCooldownRemaining > 0f)
            {
                return;
            }

            _dashRemaining = DashDuration;
            _dashCooldownRemaining = DashCooldown;
            _dashDirection = wish.sqrMagnitude > 0.0001f ? wish.normalized : _facing;

            if (_manager.Sfx != null)
            {
                _manager.Sfx.PlayDash();
            }
        }

        void MoveHorizontal(Vector3 wish, float dt)
        {
            Vector3 target;
            float acceleration;

            if (IsDashing)
            {
                target = _dashDirection * DashSpeed;
                acceleration = 240f;
            }
            else
            {
                target = wish * MoveSpeed;
                acceleration = _controller.isGrounded ? 55f : 28f;
            }

            _velocity = Vector3.MoveTowards(_velocity, target, acceleration * dt);

            if (!IsDashing && wish.sqrMagnitude > 0.0001f)
            {
                _facing = wish.normalized;
            }

            _controller.Move(new Vector3(_velocity.x, 0f, _velocity.z) * dt);
        }

        void MoveVertical(float dt)
        {
            if (_controller.isGrounded && _verticalSpeed <= 0f)
            {
                _verticalSpeed = -2f;
            }
            else
            {
                _verticalSpeed -= Gravity * dt;
            }

            _controller.Move(new Vector3(0f, _verticalSpeed * dt, 0f));
        }

        void ClampToArena()
        {
            if (_arena == null)
            {
                return;
            }

            Vector3 clamped = _arena.ClampInside(transform.position, 0.55f);
            Vector3 delta = clamped - transform.position;
            delta.y = 0f;

            if (delta.sqrMagnitude > 0.000001f)
            {
                _controller.Move(delta);
            }
        }

        void UpdateVisuals(float dt)
        {
            if (_body != null)
            {
                if (_facing.sqrMagnitude > 0.0001f)
                {
                    var desired = Quaternion.LookRotation(_facing, Vector3.up);
                    _body.rotation = Quaternion.Slerp(_body.rotation, desired, 1f - Mathf.Exp(-14f * dt));
                }

                float stretch = IsDashing ? 1.2f : 1f;
                _visualPulse = Mathf.Lerp(_visualPulse, stretch, 1f - Mathf.Exp(-10f * dt));
                _body.localScale = Vector3.one * (BodyScale * _visualPulse);
            }

            bool visible = _invulnerableRemaining <= 0f || Mathf.Repeat(_invulnerableRemaining, 0.14f) > 0.07f;
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer != null && renderer.enabled != visible)
                {
                    renderer.enabled = visible;
                }
            }
        }

        public void GrantInvulnerability(float seconds)
        {
            _invulnerableRemaining = Mathf.Max(_invulnerableRemaining, seconds);
        }

        /// <summary>Yeniden başlatmada oyuncuyu güvenli biçimde taşır.</summary>
        public void ResetTo(Vector3 position)
        {
            _controller.enabled = false;
            transform.position = position;
            _controller.enabled = true;

            _velocity = Vector3.zero;
            _verticalSpeed = 0f;
            _dashRemaining = 0f;
            _dashCooldownRemaining = 0f;
            _invulnerableRemaining = 0f;
            _visualPulse = 1f;
            _facing = Vector3.forward;
        }
    }
}
