using UnityEngine;

namespace PhoneGame
{
    /// <summary>Drives sun / moon direction, sky colour, ambient light and fog via shader globals.</summary>
    public class DayNightCycle : MonoBehaviour
    {
        public static DayNightCycle Instance { get; private set; }

        [Tooltip("Real seconds per in-game day")]
        public float dayLengthSeconds = 480f;
        public float fogStart = 55f;
        public float fogEnd = 125f;

        public float TotalDays { get; set; } = 0.3f;
        public float TimeOfDay => TotalDays - Mathf.Floor(TotalDays);
        public int Day => Mathf.FloorToInt(TotalDays) + 1;
        public bool IsNight => TimeOfDay < 0.22f || TimeOfDay > 0.8f;

        Camera cam;

        static readonly int SunDirId = Shader.PropertyToID("_PG_SunDir");
        static readonly int SunColId = Shader.PropertyToID("_PG_SunColor");
        static readonly int AmbientId = Shader.PropertyToID("_PG_Ambient");
        static readonly int FogColId = Shader.PropertyToID("_PG_FogColor");
        static readonly int FogParamsId = Shader.PropertyToID("_PG_FogParams");

        static readonly Color SkyDay = new Color(0.52f, 0.76f, 0.96f);
        static readonly Color SkyNight = new Color(0.03f, 0.05f, 0.12f);
        static readonly Color SkySunset = new Color(0.95f, 0.55f, 0.38f);
        static readonly Color AmbDay = new Color(0.46f, 0.5f, 0.58f);
        static readonly Color AmbNight = new Color(0.12f, 0.14f, 0.26f);
        static readonly Color SunNoon = new Color(1f, 0.96f, 0.86f);
        static readonly Color SunLow = new Color(1f, 0.6f, 0.35f);
        static readonly Color Moon = new Color(0.25f, 0.3f, 0.5f);

        public void Init(Camera camera)
        {
            Instance = this;
            cam = camera;
            Apply();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            TotalDays += Time.deltaTime / Mathf.Max(1f, dayLengthSeconds);
            Apply();
        }

        void Apply()
        {
            float a = (TimeOfDay - 0.25f) * Mathf.PI * 2f; // 0 = sunrise (6:00)
            Vector3 sunDir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.35f).normalized;
            float elev = sunDir.y;
            float day = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.15f, 0.25f, elev));

            Vector3 lightDir = elev >= 0f ? sunDir : new Vector3(-sunDir.x, -sunDir.y, sunDir.z);
            float horizonFade = Mathf.Clamp01(Mathf.Abs(elev) * 4f);
            Color sunCol = elev >= 0f ? Color.Lerp(SunLow, SunNoon, Mathf.SmoothStep(0f, 1f, elev / 0.45f)) : Moon;
            sunCol *= horizonFade * (elev >= 0f ? 0.85f : 1f);

            Color amb = Color.Lerp(AmbNight, AmbDay, day);
            Color sky = Color.Lerp(SkyNight, SkyDay, day);
            float sunset = Mathf.Clamp01(1f - Mathf.Abs(elev) / 0.22f);
            sky = Color.Lerp(sky, SkySunset, sunset * 0.55f);

            Shader.SetGlobalVector(SunDirId, lightDir);
            Shader.SetGlobalVector(SunColId, sunCol);
            Shader.SetGlobalVector(AmbientId, amb);
            Shader.SetGlobalVector(FogColId, sky);
            Shader.SetGlobalVector(FogParamsId, new Vector4(fogStart, fogEnd, 0f, 0f));

            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = sky;
            }
        }

        public string ClockText
        {
            get
            {
                float hours = TimeOfDay * 24f;
                int hh = Mathf.FloorToInt(hours);
                int mm = Mathf.FloorToInt((hours - hh) * 60f);
                return $"第 {Day} 天  {hh:00}:{mm:00}  {(IsNight ? "夜晚" : "白天")}";
            }
        }
    }
}
