using UnityEngine;

namespace StatusEffects
{
    /// <summary>
    /// Runtime instance of an applied StatusEffectDataSO.
    /// Pure C# class (no MonoBehaviour overhead) managed by StatusEffectController.
    /// </summary>
    public class ActiveStatusEffect
    {
        public StatusEffectDataSO Data { get; }
        public GameObject Source { get; private set; }
        public int Stacks { get; private set; }
        public float RemainingDuration { get; private set; }

        private float _tickTimer;

        public bool IsExpired => !Data.IsPermanent && RemainingDuration <= 0f;

        public float NormalizedRemainingTime
        {
            get
            {
                if (Data.IsPermanent || Data.Duration <= 0f) return 1f;
                return Mathf.Clamp01(RemainingDuration / Data.Duration);
            }
        }

        public ActiveStatusEffect(StatusEffectDataSO data, GameObject source = null)
        {
            Data = data;
            Source = source;
            Stacks = 1;
            RemainingDuration = data.Duration;
            _tickTimer = data.TickInterval;
        }

        /// <summary>
        /// Handles re-application according to the effect's StackingPolicy.
        /// Returns true if the effect's state actually changed.
        /// </summary>
        public bool HandleReapply(GameObject newSource)
        {
            if (Data.StackingPolicy == StackingPolicy.IgnoreIfActive)
            {
                return false;
            }

            if (newSource != null)
            {
                Source = newSource;
            }

            switch (Data.StackingPolicy)
            {
                case StackingPolicy.RefreshDuration:
                    if (!Data.IsPermanent)
                    {
                        RemainingDuration = Data.Duration;
                    }
                    return true;

                case StackingPolicy.StackIntensity:
                    if (Stacks < Data.MaxStacks)
                    {
                        Stacks++;
                    }
                    if (!Data.IsPermanent)
                    {
                        RemainingDuration = Data.Duration;
                    }
                    return true;

                case StackingPolicy.ExtendDuration:
                    if (!Data.IsPermanent)
                    {
                        RemainingDuration += Data.Duration;
                    }
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        /// Advances a RealTime effect by deltaTime.
        /// Returns the number of periodic ticks triggered during this frame.
        /// </summary>
        public int TickRealTime(float deltaTime)
        {
            if (Data.TickMode != TickMode.RealTime) return 0;

            int ticksTriggered = 0;

            if (Data.TickInterval > 0f && !Mathf.Approximately(Data.PeriodicHealthDelta, 0f))
            {
                _tickTimer -= deltaTime;
                while (_tickTimer <= 0f)
                {
                    ticksTriggered++;
                    _tickTimer += Data.TickInterval;
                }
            }

            if (!Data.IsPermanent)
            {
                RemainingDuration = Mathf.Max(0f, RemainingDuration - deltaTime);
            }

            return ticksTriggered;
        }

        /// <summary>
        /// Advances a TurnBased effect by 1 turn.
        /// Returns 1 if a periodic tick should fire this turn, otherwise 0.
        /// </summary>
        public int TickTurn()
        {
            if (Data.TickMode != TickMode.TurnBased) return 0;

            int ticksTriggered = (Data.TickInterval > 0f && !Mathf.Approximately(Data.PeriodicHealthDelta, 0f)) ? 1 : 0;

            if (!Data.IsPermanent)
            {
                RemainingDuration = Mathf.Max(0f, RemainingDuration - 1f);
            }

            return ticksTriggered;
        }
    }
}
