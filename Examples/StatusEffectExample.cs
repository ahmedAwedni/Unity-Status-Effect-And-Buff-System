using UnityEngine;

namespace StatusEffects.Examples
{
    /// <summary>
    /// Minimal usage example showing how to connect StatusEffectController
    /// to your own Health/Stats/UI systems without tight coupling.
    /// </summary>
    [RequireComponent(typeof(StatusEffectController))]
    public class StatusEffectExample : MonoBehaviour
    {
        [Header("Base Stats")]
        [SerializeField] private float baseAttack = 25f;
        [SerializeField] private float currentHealth = 100f;

        [Header("Sample Effects (Assign ScriptableObjects in Inspector)")]
        [SerializeField] private StatusEffectDataSO burnDebuff;
        [SerializeField] private StatusEffectDataSO attackBuff;

        private StatusEffectController _statusController;

        private void Awake()
        {
            _statusController = GetComponent<StatusEffectController>();
        }

        private void OnEnable()
        {
            _statusController.OnEffectApplied += HandleEffectApplied;
            _statusController.OnEffectUpdated += HandleEffectUpdated;
            _statusController.OnEffectTicked += HandleEffectTicked;
            _statusController.OnEffectRemoved += HandleEffectRemoved;
            _statusController.OnStatsChanged += HandleStatsChanged;
        }

        private void OnDisable()
        {
            _statusController.OnEffectApplied -= HandleEffectApplied;
            _statusController.OnEffectUpdated -= HandleEffectUpdated;
            _statusController.OnEffectTicked -= HandleEffectTicked;
            _statusController.OnEffectRemoved -= HandleEffectRemoved;
            _statusController.OnStatsChanged -= HandleStatsChanged;
        }

        [ContextMenu("Test: Apply Burn Debuff")]
        public void TestApplyBurn()
        {
            if (burnDebuff != null)
                _statusController.ApplyEffect(burnDebuff, gameObject);
        }

        [ContextMenu("Test: Apply Attack Buff")]
        public void TestApplyAttackBuff()
        {
            if (attackBuff != null)
                _statusController.ApplyEffect(attackBuff, gameObject);
        }

        [ContextMenu("Test: Cleanse All Debuffs")]
        public void TestCleanseDebuffs()
        {
            int cleared = _statusController.DispelByCategory(StatusEffectCategory.Debuff);
            Debug.Log($"[Example] Cleansed {cleared} debuff(s).");
        }

        [ContextMenu("Test: Advance 1 Turn (Turn-Based Mode)")]
        public void TestAdvanceTurn()
        {
            _statusController.AdvanceTurn();
        }

        private void HandleEffectApplied(ActiveStatusEffect effect)
        {
            Debug.Log($"[Status] Applied: {effect.Data.DisplayName} ({effect.Stacks} stack)");
        }

        private void HandleEffectUpdated(ActiveStatusEffect effect)
        {
            Debug.Log($"[Status] Updated: {effect.Data.DisplayName} -> {effect.Stacks} stack(s), {effect.RemainingDuration:F1} left");
        }

        private void HandleEffectTicked(ActiveStatusEffect effect, float healthDelta)
        {
            currentHealth += healthDelta;
            string verb = healthDelta < 0f ? "took" : "healed";
            Debug.Log($"[Status] {effect.Data.DisplayName} ticked: {verb} {Mathf.Abs(healthDelta):F1} HP (HP: {currentHealth:F1})");
        }

        private void HandleEffectRemoved(ActiveStatusEffect effect)
        {
            Debug.Log($"[Status] Expired/Removed: {effect.Data.DisplayName}");
        }

        private void HandleStatsChanged()
        {
            float effectiveAttack = _statusController.GetModifiedStat("Attack", baseAttack);
            Debug.Log($"[Stats] Effective Attack is now: {effectiveAttack:F1} (Base: {baseAttack:F1})");
        }
    }
}
