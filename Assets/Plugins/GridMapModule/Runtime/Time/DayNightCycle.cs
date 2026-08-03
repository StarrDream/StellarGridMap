using UnityEngine;
using GridMap.Module;

namespace GridMap.WorldTime
{
    /// <summary>
    /// Day/night cycle controller. Rotates directional light, adjusts ambient color,
    /// tracks day count and time-of-day. Supports speed controls (pause/1x/3x/10x).
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        [Header("Time Settings")]
        [Tooltip("Real-time seconds per full day at 1x speed")]
        [SerializeField] private float dayLengthSeconds = 300f;
        [Tooltip("Starting time of day (0=dawn, 0.5=dusk, 1=next dawn)")]
        [Range(0f, 1f)] [SerializeField] private float startTimeOfDay = 0.25f;

        [Header("Lighting")]
        [SerializeField] private Light directionalLight;
        [SerializeField] private Color dayAmbient = new Color(0.85f, 0.88f, 0.92f);
        [SerializeField] private Color nightAmbient = new Color(0.15f, 0.18f, 0.28f);
        [SerializeField] private Color dayLightColor = new Color(1f, 0.97f, 0.85f);
        [SerializeField] private Color nightLightColor = new Color(0.3f, 0.35f, 0.55f);
        [SerializeField] private float dayLightIntensity = 1.2f;
        [SerializeField] private float nightLightIntensity = 0.15f;

        public enum TimeSpeed { Paused, Normal, Fast, VeryFast }
        public TimeSpeed Speed { get; private set; } = TimeSpeed.Normal;
        public float CurrentTimeOfDay { get; private set; }
        public int CurrentDay { get; private set; } = 1;
        public bool IsNight => CurrentTimeOfDay > 0.5f;
        public float DayProgress => CurrentTimeOfDay;
        public string TimeString => FormatTime();

        public event System.Action<int> OnDayPassed;
        public event System.Action OnNightStart;
        public event System.Action OnDawn;

        private bool wasNight;

        void Start()
        {
            CurrentTimeOfDay = startTimeOfDay;
            // directionalLight is assigned via SerializedField in the editor.
            // Fallback: try parent GridMapSceneRefs.
            if (directionalLight == null)
                directionalLight = GetComponentInParent<GridMapSceneRefs>()?
                    .GetComponentInChildren<Light>();
            UpdateLighting();
        }

        void Update()
        {
            float speedMultiplier = Speed switch
            {
                TimeSpeed.Paused => 0f,
                TimeSpeed.Normal => 1f,
                TimeSpeed.Fast => 3f,
                TimeSpeed.VeryFast => 10f,
                _ => 1f
            };

            if (speedMultiplier <= 0f) return;

            float prevTime = CurrentTimeOfDay;
            CurrentTimeOfDay += (Time.deltaTime / dayLengthSeconds) * speedMultiplier;

            // Day rollover
            if (CurrentTimeOfDay >= 1f)
            {
                CurrentTimeOfDay -= 1f;
                CurrentDay++;
                OnDayPassed?.Invoke(CurrentDay);
            }

            // Night/dawn transitions
            bool isNight = IsNight;
            if (isNight && !wasNight)
                OnNightStart?.Invoke();
            else if (!isNight && wasNight)
                OnDawn?.Invoke();
            wasNight = isNight;

            UpdateLighting();
        }

        private void UpdateLighting()
        {
            if (directionalLight == null) return;

            // Sun angle: 0 at dawn (0), 90 at noon (0.25), 180 at dusk (0.5), 270 at midnight (0.75)
            float sunAngle = CurrentTimeOfDay * 360f - 90f;
            directionalLight.transform.rotation = Quaternion.Euler(sunAngle, 0f, 0f);

            // Day factor: 1 at noon, 0 at midnight
            float dayFactor = Mathf.Clamp01(Mathf.Sin(CurrentTimeOfDay * Mathf.PI));
            float nightFactor = 1f - dayFactor;

            // Smooth transition at dawn/dusk
            float smoothDay = Mathf.SmoothStep(0f, 1f, dayFactor);

            directionalLight.color = Color.Lerp(nightLightColor, dayLightColor, smoothDay);
            directionalLight.intensity = Mathf.Lerp(nightLightIntensity, dayLightIntensity, smoothDay);
            RenderSettings.ambientLight = Color.Lerp(nightAmbient, dayAmbient, smoothDay);
        }

        private string FormatTime()
        {
            // Map [0,1) to 24h clock: 0 = 06:00 (dawn), 0.5 = 18:00 (dusk)
            float hours24 = (CurrentTimeOfDay * 24f + 6f) % 24f;
            int h = Mathf.FloorToInt(hours24);
            int m = Mathf.FloorToInt((hours24 - h) * 60f);
            return $"第{CurrentDay}天 {h:D2}:{m:D2}";
        }

        // ─── Speed Control API ───

        public void SetSpeed(TimeSpeed speed) => Speed = speed;
        public void TogglePause() => Speed = Speed == TimeSpeed.Paused ? TimeSpeed.Normal : TimeSpeed.Paused;
        public void CycleSpeed()
        {
            Speed = Speed switch
            {
                TimeSpeed.Paused => TimeSpeed.Normal,
                TimeSpeed.Normal => TimeSpeed.Fast,
                TimeSpeed.Fast => TimeSpeed.VeryFast,
                TimeSpeed.VeryFast => TimeSpeed.Paused,
                _ => TimeSpeed.Normal
            };
        }
    }
}
