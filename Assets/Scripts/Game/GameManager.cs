using System.Collections.Generic;
using Blue.Core;
using Blue.World;
using UnityEngine;

namespace Blue.Gameplay
{
    public enum GamePhase
    {
        Menu,
        Playing,
        Paused,
        GameOver
    }

    /// <summary>
    /// Oyunun kalbi: faz yönetimi (menü/oynanış/duraklatma/oyun sonu), skor,
    /// shard ve avcı üretimi, kamera takibi ve IMGUI ile kod çizilen HUD.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public const int TargetShards = 6;
        public const int MaxHunters = 6;

        static readonly Vector3 PlayerSpawn = new Vector3(0f, 0.6f, 0f);
        static readonly Vector3 CameraOffset = new Vector3(0f, 27f, -25f);

        public GamePhase Phase { get; private set; } = GamePhase.Menu;
        public bool IsPlaying => Phase == GamePhase.Playing;

        public Sfx Sfx { get; private set; }
        public Arena Arena { get; private set; }
        public PlayerController Player { get; private set; }

        public int Score { get; private set; }
        public int BestScore { get; private set; }

        readonly List<Shard> _shards = new List<Shard>();
        readonly List<Hunter> _hunters = new List<Hunter>();

        Transform _dynamicRoot;
        Camera _camera;
        Vector3 _cameraVelocity;

        float _hunterSpawnTimer;
        float _elapsed;
        GUIStyle _titleStyle;
        GUIStyle _bigStyle;
        GUIStyle _labelStyle;
        GUIStyle _boxStyle;

        public static GameManager Create()
        {
            var go = new GameObject("GameManager");
            var manager = go.AddComponent<GameManager>();
            manager.Bootstrap();
            return manager;
        }

        void Bootstrap()
        {
            BestScore = PlayerPrefs.GetInt("Blue.Best", 0);

            Sfx = gameObject.AddComponent<Sfx>();
            Sfx.Initialize();

            var root = new GameObject("World").transform;

            Arena = Arena.Build(root);

            var dynamicRoot = new GameObject("Dynamic").transform;
            dynamicRoot.SetParent(root, false);
            _dynamicRoot = dynamicRoot;

            Player = PlayerController.Spawn(dynamicRoot, Arena, this, PlayerSpawn);

            SetupCameraAndLight(root);

            for (int i = 0; i < TargetShards; i++)
            {
                SpawnShard();
            }

            _hunterSpawnTimer = 2.5f;
            Phase = GamePhase.Menu;
        }

        void SetupCameraAndLight(Transform root)
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(root, false);

            _camera = cameraObject.AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Art.Background;
            _camera.fieldOfView = 50f;
            _camera.nearClipPlane = 0.3f;
            _camera.farClipPlane = 220f;

            cameraObject.AddComponent<AudioListener>();
            cameraObject.transform.position = CameraOffset;
            cameraObject.transform.LookAt(Vector3.zero);

            var lightObject = new GameObject("Sun");
            lightObject.transform.SetParent(root, false);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.97f, 0.92f);
            light.intensity = 1.05f;
            lightObject.transform.rotation = Quaternion.Euler(52f, -38f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.30f, 0.36f, 0.48f);
        }

        void Update()
        {
            switch (Phase)
            {
                case GamePhase.Menu:
                    if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
                    {
                        StartGame();
                    }
                    break;

                case GamePhase.Playing:
                    if (Input.GetKeyDown(KeyCode.Escape))
                    {
                        PauseGame();
                        break;
                    }
                    UpdateGameplay();
                    break;

                case GamePhase.Paused:
                    if (Input.GetKeyDown(KeyCode.Escape))
                    {
                        ResumeGame();
                    }
                    break;

                case GamePhase.GameOver:
                    if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Space))
                    {
                        RestartGame();
                    }
                    break;
            }

            FollowCamera();
        }

        void UpdateGameplay()
        {
            _elapsed += Time.deltaTime;

            // Sürekli shard üretimi.
            while (_shards.Count < TargetShards)
            {
                SpawnShard();
            }

            // Zamanla artan avcı baskısı.
            _hunterSpawnTimer -= Time.deltaTime;
            if (_hunterSpawnTimer <= 0f && _hunters.Count < MaxHunters)
            {
                SpawnHunter();
                float pressure = Mathf.Clamp01(_elapsed / 150f);
                _hunterSpawnTimer = Mathf.Lerp(9f, 4.5f, pressure);
            }
        }

        // ---- Olaylar (Shard/Hunter çağırır) --------------------------------

        public void OnShardCollected(Shard shard)
        {
            if (shard == null || !IsPlaying)
            {
                return;
            }

            _shards.Remove(shard);
            Destroy(shard.gameObject);

            Score += 10;
            Sfx.PlayPickup();
        }

        public void OnHunterKilled(Hunter hunter)
        {
            if (hunter == null || !IsPlaying)
            {
                return;
            }

            _hunters.Remove(hunter);
            Destroy(hunter.gameObject);

            Score += 50;
            Sfx.PlayKill();
        }

        public void OnPlayerHit(Hunter hunter)
        {
            if (!IsPlaying)
            {
                return;
            }

            Sfx.PlayGameOver();

            if (Score > BestScore)
            {
                BestScore = Score;
                PlayerPrefs.SetInt("Blue.Best", BestScore);
                PlayerPrefs.Save();
            }

            Phase = GamePhase.GameOver;

            if (hunter != null)
            {
                // Görsel geri bildirim: avcı zıplar.
                hunter.transform.localScale = Vector3.one * 1.4f;
            }
        }

        // ---- Faz geçişleri -------------------------------------------------

        void StartGame()
        {
            Phase = GamePhase.Playing;
            _elapsed = 0f;
            _hunterSpawnTimer = 2.5f;

            if (Player != null)
            {
                Player.GrantInvulnerability(1.5f);
            }

            Sfx.PlayStart();
        }

        void PauseGame()
        {
            Phase = GamePhase.Paused;
            Time.timeScale = 0f;
        }

        void ResumeGame()
        {
            Phase = GamePhase.Playing;
            Time.timeScale = 1f;
        }

        void RestartGame()
        {
            Time.timeScale = 1f;

            // Dinamik nesneleri temizle.
            for (int i = _shards.Count - 1; i >= 0; i--)
            {
                if (_shards[i] != null)
                {
                    Destroy(_shards[i].gameObject);
                }
            }
            _shards.Clear();

            for (int i = _hunters.Count - 1; i >= 0; i--)
            {
                if (_hunters[i] != null)
                {
                    Destroy(_hunters[i].gameObject);
                }
            }
            _hunters.Clear();

            Score = 0;
            Player.ResetTo(PlayerSpawn);

            for (int i = 0; i < TargetShards; i++)
            {
                SpawnShard();
            }

            StartGame();
        }

        // ---- Üretim --------------------------------------------------------

        void SpawnShard()
        {
            Vector3 avoid = Player != null ? Player.transform.position : Vector3.zero;
            Vector3 position = Arena.RandomOpenPoint(avoid, 5f);
            var shard = Shard.Spawn(_dynamicRoot, Arena, this, position);
            _shards.Add(shard);
        }

        void SpawnHunter()
        {
            Vector3 position = Arena.RandomEdgePoint();
            var hunter = Hunter.Spawn(_dynamicRoot, Arena, this, position);
            _hunters.Add(hunter);
        }

        void FollowCamera()
        {
            if (_camera == null || Player == null)
            {
                return;
            }

            Vector3 target = Player.transform.position + CameraOffset;
            _camera.transform.position = Vector3.SmoothDamp(
                _camera.transform.position,
                target,
                ref _cameraVelocity,
                0.35f);

            Vector3 lookTarget = Player.transform.position + Vector3.up * 0.5f;
            _camera.transform.LookAt(lookTarget);
        }

        // ---- HUD (IMGUI, sıfır kurulum) ------------------------------------

        void EnsureStyles()
        {
            if (_titleStyle != null)
            {
                return;
            }

            _titleStyle = new GUIStyle
            {
                fontSize = 96,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Art.PlayerColor }
            };

            _bigStyle = new GUIStyle
            {
                fontSize = 42,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            _labelStyle = new GUIStyle
            {
                fontSize = 26,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperLeft,
                normal = { textColor = Color.white }
            };

            _boxStyle = new GUIStyle
            {
                fontSize = 24,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.85f, 0.93f, 1f) }
            };
        }

        void OnGUI()
        {
            EnsureStyles();

            float width = Screen.width;
            float height = Screen.height;

            // Skor paneli (her fazda görünür).
            GUI.Label(new Rect(20, 14, 420, 44), "SKOR  " + Score, _labelStyle);
            GUI.Label(new Rect(20, 52, 420, 36), "EN İYİ  " + BestScore, _labelStyle);

            // Dalış göstergesi.
            if (Player != null && Phase == GamePhase.Playing)
            {
                GUI.Label(new Rect(width - 240, 14, 220, 30), "DALIŞ", _labelStyle);
                float charge = Player.DashCharge;
                Color previous = GUI.color;
                GUI.color = charge >= 1f ? Art.PlayerColor : new Color(1f, 1f, 1f, 0.35f);
                GUI.DrawTexture(new Rect(width - 240, 46, 220 * charge, 14), Texture2D.whiteTexture);
                GUI.color = previous;
            }

            switch (Phase)
            {
                case GamePhase.Menu:
                    DrawCentered(height, "BLUE",
                        "BOŞLUK veya tıkla ile başla\n\n" +
                        "WASD / Ok tuşları — hareket\n" +
                        "BOŞLUK — dalış (avcıyı devirir)\n" +
                        "ESC — duraklat\n\n" +
                        "Parçaları topla, avcılardan kaçın!");
                    break;

                case GamePhase.Paused:
                    DrawCentered(height, "DURAKLATILDI", "ESC ile devam et");
                    break;

                case GamePhase.GameOver:
                    DrawCentered(height, "OYUN BİTTİ",
                        "Skor: " + Score + "   —   En iyi: " + BestScore + "\n\n" +
                        "R veya BOŞLUK ile yeniden başla");
                    break;
            }
        }

        void DrawCentered(float height, string title, string body)
        {
            float center = height * 0.42f;
            GUI.Label(new Rect(0, center - 110, Screen.width, 120), title, _titleStyle);
            GUI.Label(new Rect(0, center + 30, Screen.width, 260), body, _boxStyle);
        }
    }
}
