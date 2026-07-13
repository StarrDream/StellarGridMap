using UnityEngine;
using GridMap.Economy;
using GridMap.Citizens;
using GridMap.WorldTime;

namespace GridMap.Survival
{
    /// <summary>
    /// Survival mechanics: tracks settlement health, threat level, and game-over state.
    /// Reacts to day/night cycle events and citizen population.
    /// </summary>
    public class SurvivalSystem : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CitizenSystem citizenSystem;
        [SerializeField] private ResourceInventory inventory;
        [SerializeField] private DayNightCycle dayNightCycle;

        [Header("Health")]
        [Range(0f, 1f)] public float settlementHealth = 1f;
        [Tooltip("Health lost per starvation tick")]
        [SerializeField] private float starvationDamage = 0.15f;
        [Tooltip("Health regained per well-fed tick")]
        [SerializeField] private float wellFedRegen = 0.05f;

        [Header("Threat")]
        [Range(0f, 1f)] public float threatLevel;
        [Tooltip("Threat increase per night")]
        [SerializeField] private float threatPerNight = 0.08f;
        [Tooltip("Threat decrease per day")]
        [SerializeField] private float threatDecayPerDay = 0.03f;

        public bool IsGameOver { get; private set; }
        public string GameOverReason { get; private set; }

        public event System.Action<float> OnHealthChanged;
        public event System.Action<float> OnThreatChanged;
        public event System.Action<string> OnGameOver;

        void Start()
        {
            if (dayNightCycle != null)
            {
                dayNightCycle.OnDayPassed += OnDayPassed;
                dayNightCycle.OnNightStart += OnNightStart;
                dayNightCycle.OnDawn += OnDawn;
            }
        }

        void OnDestroy()
        {
            if (dayNightCycle != null)
            {
                dayNightCycle.OnDayPassed -= OnDayPassed;
                dayNightCycle.OnNightStart -= OnNightStart;
                dayNightCycle.OnDawn -= OnDawn;
            }
        }

        // ─── Event Handlers ───

        private void OnDayPassed(int day)
        {
            // Decay threat during day
            threatLevel = Mathf.Max(0f, threatLevel - threatDecayPerDay);
            OnThreatChanged?.Invoke(threatLevel);

            // Check population
            if (citizenSystem != null && citizenSystem.TotalPopulation <= 0 && !IsGameOver)
            {
                TriggerGameOver("所有居民已灭亡");
            }

            Debug.Log($"[Survival] Day {day} | Health:{settlementHealth:F1} Threat:{threatLevel:F1}");
        }

        private void OnNightStart()
        {
            // Increase threat at night
            threatLevel = Mathf.Min(1f, threatLevel + threatPerNight);
            OnThreatChanged?.Invoke(threatLevel);

            // Check food for overnight survival
            if (citizenSystem != null && inventory != null)
            {
                int food = inventory.Get(4); // typeId 4 = food
                int needed = citizenSystem.TotalPopulation * 2;

                if (food < needed)
                {
                    settlementHealth = Mathf.Max(0f, settlementHealth - starvationDamage);
                    OnHealthChanged?.Invoke(settlementHealth);
                    Debug.LogWarning($"[Survival] Starvation! Food:{food}/{needed} Health:{settlementHealth:F1}");

                    if (settlementHealth <= 0f && !IsGameOver)
                        TriggerGameOver("饥饿导致殖民地覆灭");
                }
                else
                {
                    settlementHealth = Mathf.Min(1f, settlementHealth + wellFedRegen);
                    OnHealthChanged?.Invoke(settlementHealth);
                }
            }
        }

        private void OnDawn()
        {
            // Dawn: small opportunity for recovery
            // (threat decay happens at day passage)
        }

        // ─── Game Over ───

        private void TriggerGameOver(string reason)
        {
            IsGameOver = true;
            GameOverReason = reason;
            OnGameOver?.Invoke(reason);
            Debug.LogError($"[Survival] GAME OVER: {reason}");
        }

        /// <summary>Reset survival state (new game)</summary>
        public void Reset()
        {
            settlementHealth = 1f;
            threatLevel = 0f;
            IsGameOver = false;
            GameOverReason = "";
            OnHealthChanged?.Invoke(settlementHealth);
            OnThreatChanged?.Invoke(threatLevel);
        }

        /// <summary>Get threat level label</summary>
        public string GetThreatLabel() => threatLevel switch
        {
            < 0.2f => "安全",
            < 0.4f => "低",
            < 0.6f => "中",
            < 0.8f => "高",
            _ => "危险"
        };
    }
}
