using System.Collections.Generic;
using UnityEngine;

namespace StatusEffects
{
    [CreateAssetMenu(fileName = "NewStatusEffect", menuName = "Systems/Status Effect Data")]
    public class StatusEffectDataSO : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Unique identifier used for lookups, stacking, and removal (e.g., 'burn', 'haste').")]
        [SerializeField] private string effectId = "status_effect_id";
        [SerializeField] private string displayName = "New Status Effect";
        [TextArea(2, 4)]
        [SerializeField] private string description;
        [SerializeField] private Sprite icon;
        [SerializeField] private StatusEffectCategory category = StatusEffectCategory.Buff;

        [Header("Duration & Ticking")]
        [SerializeField] private TickMode tickMode = TickMode.RealTime;
        [Tooltip("Duration in seconds (RealTime) or turns (TurnBased). Set <= 0 for permanent until dispelled.")]
        [SerializeField] private float duration = 5f;
        [Tooltip("Seconds between periodic ticks in RealTime mode (0 = disabled). In TurnBased mode, ticks once per turn if > 0.")]
        [SerializeField] private float tickInterval = 1f;

        [Header("Stacking & Dispel")]
        [SerializeField] private StackingPolicy stackingPolicy = StackingPolicy.RefreshDuration;
        [Min(1)]
        [SerializeField] private int maxStacks = 3;
        [SerializeField] private bool isDispellable = true;

        [Header("Gameplay Effects")]
        [Tooltip("Per-stack health change on each tick. Negative = Damage over Time (DoT), Positive = Heal over Time (HoT).")]
        [SerializeField] private float periodicHealthDelta = 0f;
        [Tooltip("Stat modifiers active while this effect is applied. Values scale linearly with stack count.")]
        [SerializeField] private List<StatModifier> statModifiers = new List<StatModifier>();

        public string EffectId => effectId;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public StatusEffectCategory Category => category;

        public TickMode TickMode => tickMode;
        public float Duration => duration;
        public float TickInterval => tickInterval;
        public bool IsPermanent => duration <= 0f;

        public StackingPolicy StackingPolicy => stackingPolicy;
        public int MaxStacks => maxStacks;
        public bool IsDispellable => isDispellable;

        public float PeriodicHealthDelta => periodicHealthDelta;
        public IReadOnlyList<StatModifier> StatModifiers => statModifiers;
    }
}
