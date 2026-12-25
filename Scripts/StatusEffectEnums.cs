using System;

namespace StatusEffects
{
    public enum StatusEffectCategory
    {
        Buff,
        Debuff,
        Neutral
    }

    public enum StackingPolicy
    {
        /// <summary>Resets remaining duration to full without increasing stack count.</summary>
        RefreshDuration,

        /// <summary>Increases stack count up to MaxStacks and refreshes remaining duration.</summary>
        StackIntensity,

        /// <summary>Adds the effect's base duration onto the current remaining duration.</summary>
        ExtendDuration,

        /// <summary>Ignores the new application if this effect is already active.</summary>
        IgnoreIfActive
    }

    public enum TickMode
    {
        /// <summary>Duration and periodic ticks advance in real-time via Time.deltaTime.</summary>
        RealTime,

        /// <summary>Duration and periodic ticks advance only when AdvanceTurn() is called.</summary>
        TurnBased
    }

    public enum StatModifierType
    {
        /// <summary>Added directly to the base stat (e.g., +15 Attack).</summary>
        Flat,

        /// <summary>Summed as a percentage bonus (e.g., 0.20 = +20%).</summary>
        PercentAdd,

        /// <summary>Applied multiplicatively after Flat and PercentAdd (e.g., 0.25 = x1.25).</summary>
        PercentMultiply
    }

    [Serializable]
    public struct StatModifier
    {
        public string statId;
        public StatModifierType modifierType;
        public float value;

        public StatModifier(string statId, StatModifierType modifierType, float value)
        {
            this.statId = statId;
            this.modifierType = modifierType;
            this.value = value;
        }
    }
}
