# Unity Status Effect & Buff System

A lightweight, decoupled, `ScriptableObject`-driven **Buff, Debuff, and Status Effect** framework for Unity. Designed to work seamlessly in both **Real-Time Action RPGs** and **Turn-Based Strategy / RPG** games with zero external dependencies.

---

## Key Features

- **Data-Driven Design (`ScriptableObject`):** Create buffs, debuffs, DoTs (Poison, Burn), and HoTs (Regeneration) directly in the Unity Inspector without writing new subclasses for every effect.
- **Dual Tick Modes (`RealTime` & `TurnBased`):** Automatically ticks real-time effects in `Update()`, or advances turn-based effects deterministically via `AdvanceTurn()`.
- **4 Built-In Stacking Policies:**
  - `RefreshDuration` — resets the timer without increasing intensity.
  - `StackIntensity` — increments stacks up to `MaxStacks` and refreshes duration.
  - `ExtendDuration` — adds extra duration onto the remaining timer.
  - `IgnoreIfActive` — prevents duplicate re-applications.
- **Standard RPG Stat Modifier Pipeline:** Supports `Flat`, `PercentAdd`, and `PercentMultiply` modifiers scaled cleanly by stack count.
- **Fully Decoupled Events:** Exposes `OnEffectApplied`, `OnEffectUpdated`, `OnEffectTicked`, `OnEffectRemoved`, and `OnStatsChanged` so your Health, UI, and VFX systems stay independent.
- **Category Dispel Support:** Cleanse all dispellable `Debuff`s (or strip enemy `Buff`s) in a single call while respecting `isDispellable = false` (e.g., boss auras or curses).

---

## Architecture Overview

```mermaid
flowchart LR
    SO["StatusEffectDataSO\n(ScriptableObject Asset)"] -->|"ApplyEffect()"| CTRL["StatusEffectController\n(MonoBehaviour)"]
    CTRL -->|"Creates & Tracks"| INST["ActiveStatusEffect\n(Pure C# Runtime State)"]
    CTRL -->|"OnEffectApplied / Updated / Removed"| UI["UI Icons & VFX"]
    CTRL -->|"OnEffectTicked(effect, delta)"| HP["Health System (DoT / HoT)"]
    CTRL -->|"GetModifiedStat(statId, base)"| STATS["Combat & Movement Stats"]
```

### Stat Calculation Order

When calling `GetModifiedStat(statId, baseValue)`, all active modifiers for `statId` are evaluated in standard RPG order:

$$\text{Final} = (\text{Base} + \sum \text{Flat}) \times \left(1 + \sum \text{PercentAdd}\right) \times \prod (1 + \text{PercentMultiply})$$

Each modifier's value is multiplied by its active effect's current `Stacks`.

---

## Project Structure

```text
Unity-Status-Effect-And-Buff-System/
├── Scripts/
│   ├── StatusEffectEnums.cs          # Categories, StackingPolicy, TickMode, StatModifier
│   ├── StatusEffectDataSO.cs         # Designer-facing ScriptableObject definition
│   ├── ActiveStatusEffect.cs         # Pure C# runtime instance (duration, stacks, ticks)
│   └── StatusEffectController.cs     # Drop-in MonoBehaviour manager & event hub
├── Examples/
│   └── StatusEffectExample.cs        # Minimal integration example with Inspector ContextMenu tests
├── LICENSE
└── README.md
```

---

## Quick Start

1. Drop the `Scripts/` folder into your Unity project's `Assets/` directory.
2. Right-click in the Project window → **Create → Systems → Status Effect Data** to author a buff or debuff asset (e.g., *Burn*, *Haste*, *Armor Break*).
3. Attach `StatusEffectController` to any Player, Enemy, or Boss `GameObject`.
4. Apply effects and subscribe to events from your combat, health, or UI scripts:

```csharp
using StatusEffects;
using UnityEngine;

public class CombatUnit : MonoBehaviour
{
    [SerializeField] private StatusEffectController statusController;
    [SerializeField] private StatusEffectDataSO burnEffect;
    [SerializeField] private float baseAttack = 25f;

    private void OnEnable()
    {
        statusController.OnEffectTicked += (effect, hpDelta) =>
        {
            Debug.Log($"{effect.Data.DisplayName} ticked for {hpDelta} HP");
        };
    }

    public void Ignite(GameObject attacker)
    {
        statusController.ApplyEffect(burnEffect, attacker);
    }

    public float GetCurrentAttack()
    {
        return statusController.GetModifiedStat("Attack", baseAttack);
    }

    // For turn-based combat, call this at the start or end of the unit's turn:
    public void EndTurn()
    {
        statusController.AdvanceTurn();
    }
}
```

---

## License

MIT License — feel free to use, modify, and extend in personal or commercial Unity projects. See [LICENSE](LICENSE).
