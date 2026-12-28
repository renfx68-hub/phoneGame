using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PhoneGame
{
    /// <summary>
    /// Entry point. Boots automatically in any scene (no manual scene setup needed) and builds
    /// the whole game at runtime: world, village, player, camera, enemies and UI.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public Inventory Inventory { get; private set; }
        public QuestSystem Quests { get; private set; }
        public WorldState World { get; private set; }
        public int Seed { get; private set; }

        public const float AutosaveInterval = 30f;

        bool suppressSave;
        float autosaveTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureExists();
        }

        static void OnSceneLoaded(Scene s, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) EnsureExists();
        }

        static void EnsureExists()
        {
            if (Instance != null) return;
#if UNITY_2023_1_OR_NEWER
            if (FindFirstObjectByType<GameManager>() != null) return;
#else
            if (FindObjectOfType<GameManager>() != null) return;
#endif
            new GameObject("[PhoneGame]").AddComponent<GameManager>();
        }

        public static Vector3 SpawnPoint()
        {
            const float x = 0f, z = 7f;
            return new Vector3(x, TerrainSampler.Height(x, z) + 0.2f, z);
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            GameEvents.ClearAll();
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Time.timeScale = 1f;

            bool loaded = SaveSystem.TryLoad(out SaveData data);
            Seed = loaded ? data.seed : Random.Range(1, 999999);
            TerrainSampler.Init(Seed);

            Inventory = new Inventory();
            World = new WorldState();
            Quests = new QuestSystem(Inventory);

            Camera cam = SetupCamera();

            var dayNight = new GameObject("DayNight").AddComponent<DayNightCycle>();
            dayNight.transform.SetParent(transform, false);
            dayNight.Init(cam);
            dayNight.TotalDays = loaded ? data.totalDays : 0.3f;

            if (loaded)
            {
                Inventory.Import(data);
                World.Import(data);
                Quests.Import(data);
            }

            VillageBuilder.Build(transform);

            Vector3 spawn = SpawnPoint();
            if (loaded)
            {
                spawn = new Vector3(data.px, data.py, data.pz);
                float ground = TerrainSampler.Height(spawn.x, spawn.z);
                if (spawn.y < ground) spawn.y = ground + 0.2f;
            }

            var streamer = new GameObject("World").AddComponent<WorldStreamer>();
            streamer.transform.SetParent(transform, false);
            streamer.GenerateAround(spawn, 1);

            var player = PlayerController.Create(spawn, transform);
            var stats = player.GetComponent<PlayerStats>();
            if (loaded) stats.Load(data.level, data.xp, data.hp);
            streamer.Init(player.transform);
            player.SetCamera(cam.transform);

            var camCtrl = cam.GetComponent<CameraController>();
            if (camCtrl == null) camCtrl = cam.gameObject.AddComponent<CameraController>();
            camCtrl.Init(player.transform);

            var spawner = new GameObject("Enemies").AddComponent<EnemySpawner>();
            spawner.transform.SetParent(transform, false);

            UIManager.Create(transform);

            if (!loaded) GameEvents.RaiseToast("欢迎来到新大陆！去找村长聊聊吧");
            else GameEvents.RaiseToast("存档已读取");
        }

        Camera SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                go.transform.SetParent(transform, false);
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 220f;
            cam.fieldOfView = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            return cam;
        }

        void Update()
        {
            autosaveTimer += Time.unscaledDeltaTime;
            if (autosaveTimer >= AutosaveInterval)
            {
                autosaveTimer = 0f;
                Save();
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        void OnApplicationQuit() => Save();

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Save()
        {
            if (suppressSave || Instance != this) return;
            var player = PlayerController.Instance;
            var stats = PlayerStats.Instance;
            if (player == null || stats == null) return;

            var d = new SaveData { seed = Seed };
            Vector3 p = stats.IsDead ? SpawnPoint() : player.transform.position;
            d.px = p.x; d.py = p.y; d.pz = p.z;
            d.hp = stats.IsDead ? stats.MaxHp : stats.Hp;
            d.level = stats.Level;
            d.xp = stats.Xp;
            d.totalDays = DayNightCycle.Instance != null ? DayNightCycle.Instance.TotalDays : 0.3f;
            Inventory.Export(d);
            World.Export(d);
            Quests.Export(d);
            SaveSystem.Write(d);
        }

        /// <summary>Deletes the save and rebuilds a brand new random world.</summary>
        public void NewWorld()
        {
            suppressSave = true;
            SaveSystem.Delete();
            Time.timeScale = 1f;
            var restarter = new GameObject("Restarter").AddComponent<Restarter>();
            restarter.StartCoroutine(restarter.Run());
            Destroy(gameObject);
        }

        class Restarter : MonoBehaviour
        {
            public IEnumerator Run()
            {
                yield return null;
                EnsureExists();
                Destroy(gameObject);
            }
        }
    }
}
