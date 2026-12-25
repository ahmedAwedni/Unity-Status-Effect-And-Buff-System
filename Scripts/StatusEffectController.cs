using System;
using System.Collections.Generic;
using UnityEngine;

namespace StatusEffects
{
    /// <summary>
    /// Drop-in component that manages buffs, debuffs, periodic ticks, and stat modifiers
    /// for any character, enemy, or boss. Supports both Real-Time and Turn-Based games.
    /// </summary>
    public class StatusEffectController : MonoBehaviour
    {
        private readonly List<ActiveStatusEffect> _activeEffects = new List<ActiveStatusEffect>();

        public IReadOnlyList<ActiveStatusEffect> ActiveEffects => _activeEffects;

        /// <summary>Fired when a brand-new status effect is applied.</summary>
        public event Action<ActiveStatusEffect> OnEffectApplied;

        /// <summary>Fired when an existing status effect is refreshed, extended, or stacked.</summary>
        public event Action<ActiveStatusEffect> OnEffectUpdated;

        /// <summary>Fired on periodic DoT/HoT ticks. Float parameter is total health delta (scaled by stacks).</summary>
        public event Action<ActiveStatusEffect, float> OnEffectTicked;

        /// <summary>Fired when an effect expires or is manually removed/dispelled.</summary>
        public event Action<ActiveStatusEffect> OnEffectRemoved;

        /// <summary>Fired whenever any stat-modifying effect is added, stacked, or removed.</summary>
        public event Action OnStatsChanged;

        private void Update()
        {
            if (_activeEffects.Count == 0) return;

            float dt = Time.deltaTime;
            bool statsDirty = false;

            // Iterate backwards so expiring effects can be removed safely with zero allocations
            for (int i = _activeEffects.Count - 1; i >= 0; i--)
            {
                ActiveStatusEffect effect = _activeEffects[i];
                if (effect.Data.TickMode != TickMode.RealTime) continue;

                int ticks = effect.TickRealTime(dt);
                for (int t = 0; t < ticks; t++)
                {
                    float delta = effect.Data.PeriodicHealthDelta * effect.Stacks;
                    OnEffectTicked?.Invoke(effect, delta);
                }

                if (effect.IsExpired)
                {
                    _activeEffects.RemoveAt(i);
                    OnEffectRemoved?.Invoke(effect);
                    if (effect.Data.StatModifiers.Count > 0) statsDirty = true;
                }
            }

            if (statsDirty)
            {
                OnStatsChanged?.Invoke();
            }
        }

        /// <summary>
        /// Advances all TurnBased status effects by one turn.
        /// Call this at the start or end of a unit's turn in turn-based RPGs.
        /// </summary>
        public void AdvanceTurn()
        {
            if (_activeEffects.Count == 0) return;

            bool statsDirty = false;

            for (int i = _activeEffects.Count - 1; i >= 0; i--)
            {
                ActiveStatusEffect effect = _activeEffects[i];
                if (effect.Data.TickMode != TickMode.TurnBased) continue;

                int ticks = effect.TickTurn();
                if (ticks > 0)
                {
                    float delta = effect.Data.PeriodicHealthDelta * effect.Stacks;
                    OnEffectTicked?.Invoke(effect, delta);
                }

                if (effect.IsExpired)
                {
                    _activeEffects.RemoveAt(i);
                    OnEffectRemoved?.Invoke(effect);
                    if (effect.Data.StatModifiers.Count > 0) statsDirty = true;
                }
            }

            if (statsDirty)
            {
                OnStatsChanged?.Invoke();
            }
        }

        /// <summary>
        /// Applies a status effect or updates an existing one based on its StackingPolicy.
        /// </summary>
        public ActiveStatusEffect ApplyEffect(StatusEffectDataSO data, GameObject source = null)
        {
            if (data == null)
            {
                Debug.LogWarning("[StatusEffectController] Attempted to apply a null StatusEffectDataSO.", this);
                return null;
            }

            ActiveStatusEffect existing = FindEffect(data.EffectId);
            if (existing != null)
            {
                bool changed = existing.HandleReapply(source);
                if (changed)
                {
                    OnEffectUpdated?.Invoke(existing);
                    if (data.StatModifiers.Count > 0)
                    {
                        OnStatsChanged?.Invoke();
                    }
                }
                return existing;
            }

            var created = new ActiveStatusEffect(data, source);
            _activeEffects.Add(created);
            OnEffectApplied?.Invoke(created);

            if (data.StatModifiers.Count > 0)
            {
                OnStatsChanged?.Invoke();
            }

            return created;
        }

        public bool RemoveEffect(string effectId)
        {
            for (int i = _activeEffects.Count - 1; i >= 0; i--)
            {
                if (_activeEffects[i].Data.EffectId == effectId)
                {
                    ActiveStatusEffect removed = _activeEffects[i];
                    _activeEffects.RemoveAt(i);
                    OnEffectRemoved?.Invoke(removed);

                    if (removed.Data.StatModifiers.Count > 0)
                    {
                        OnStatsChanged?.Invoke();
                    }
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Removes all dispellable effects matching the given category (e.g., Cleanse all Debuffs).
        /// </summary>
        public int DispelByCategory(StatusEffectCategory category)
        {
            int removedCount = 0;
            bool statsDirty = false;

            for (int i = _activeEffects.Count - 1; i >= 0; i--)
            {
                ActiveStatusEffect effect = _activeEffects[i];
                if (effect.Data.Category == category && effect.Data.IsDispellable)
                {
                    _activeEffects.RemoveAt(i);
                    OnEffectRemoved?.Invoke(effect);
                    removedCount++;
                    if (effect.Data.StatModifiers.Count > 0) statsDirty = true;
                }
            }

            if (statsDirty)
            {
                OnStatsChanged?.Invoke();
            }

            return removedCount;
        }

        public void ClearAllEffects()
        {
            if (_activeEffects.Count == 0) return;

            bool statsDirty = false;
            for (int i = _activeEffects.Count - 1; i >= 0; i--)
            {
                ActiveStatusEffect effect = _activeEffects[i];
                _activeEffects.RemoveAt(i);
                OnEffectRemoved?.Invoke(effect);
                if (effect.Data.StatModifiers.Count > 0) statsDirty = true;
            }

            if (statsDirty)
            {
                OnStatsChanged?.Invoke();
            }
        }

        public bool HasEffect(string effectId) => FindEffect(effectId) != null;

        public int GetStacks(string effectId)
        {
            ActiveStatusEffect effect = FindEffect(effectId);
            return effect != null ? effect.Stacks : 0;
        }

        /// <summary>
        /// Evaluates a stat after applying all active modifiers in standard RPG order:
        /// Final = (Base + Flat) * (1 + Sum(PercentAdd)) * Product(1 + PercentMultiply)
        /// </summary>
        public float GetModifiedStat(string statId, float baseValue)
        {
            float flatSum = 0f;
            float percentAddSum = 0f;
            float percentMultiplyProduct = 1f;

            for (int i = 0; i < _activeEffects.Count; i++)
            {
                ActiveStatusEffect effect = _activeEffects[i];
                var modifiers = effect.Data.StatModifiers;

                for (int m = 0; m < modifiers.Count; m++)
                {
                    StatModifier mod = modifiers[m];
                    if (!string.Equals(mod.statId, statId, StringComparison.OrdinalIgnoreCase)) continue;

                    float scaledValue = mod.value * effect.Stacks;

                    switch (mod.modifierType)
                    {
                        case StatModifierType.Flat:
                            flatSum += scaledValue;
                            break;
                        case StatModifierType.PercentAdd:
                            percentAddSum += scaledValue;
                            break;
                        case StatModifierType.PercentMultiply:
                            percentMultiplyProduct *= 1f + scaledValue;
                            break;
                    }
                }
            }

            return (baseValue + flatSum) * (1f + percentAddSum) * percentMultiplyProduct;
        }

        private ActiveStatusEffect FindEffect(string effectId)
        {
            for (int i = 0; i < _activeEffects.Count; i++)
            {
                if (_activeEffects[i].Data.EffectId == effectId)
                {
                    return _activeEffects[i];
                }
            }
            return null;
        }
    }
}
