namespace CG.CombatFramework
{
    public enum FiringEndReason
    {
        None,
        Fired,
        Released,
        Completed,
        Interrupted,
        Cancelled
    }

    public readonly struct FiredEvent : ICombatEvent
    {
        public readonly IUnit Unit;
        public readonly Ability Ability;
        public readonly float Power;
        public FiredEvent(IUnit unit, Ability ability, float power)
        {
            Unit = unit;
            Ability = ability;
            Power = power;
        }
    }

    public readonly struct FireBlockedEvent : ICombatEvent
    {
        public readonly IUnit Unit;
        public readonly Ability Ability;
        public readonly FireBlockReason Reason;
        public FireBlockedEvent(IUnit unit, Ability ability, FireBlockReason reason)
        {
            Unit = unit;
            Ability = ability;
            Reason = reason;
        }
    }

    public readonly struct FiringPhaseChangedEvent : ICombatEvent
    {
        public readonly IUnit Unit;
        public readonly Ability Ability;
        public readonly FiringPhase Previous;
        public readonly FiringPhase Current;
        public readonly FiringEndReason EndReason;
        public readonly float Elapsed;
        public FiringPhaseChangedEvent(IUnit unit, Ability ability, FiringPhase previous,
            FiringPhase current, FiringEndReason endReason, float elapsed)
        {
            Unit = unit;
            Ability = ability;
            Previous = previous;
            Current = current;
            EndReason = endReason;
            Elapsed = elapsed;
        }
    }

    public readonly struct AbilityChargedEvent : ICombatEvent
    {
        public readonly IUnit Unit;
        public readonly Ability Ability;
        public AbilityChargedEvent(IUnit unit, Ability ability)
        {
            Unit = unit;
            Ability = ability;
        }
    }

    public readonly struct AbilityEquippedEvent : ICombatEvent
    {
        public readonly IUnit Unit;
        public readonly AbilitySlot Slot;
        public readonly Ability Ability;
        public AbilityEquippedEvent(IUnit unit, AbilitySlot slot, Ability ability)
        {
            Unit = unit;
            Slot = slot;
            Ability = ability;
        }
    }

    public readonly struct AbilityUnequippedEvent : ICombatEvent
    {
        public readonly IUnit Unit;
        public readonly AbilitySlot Slot;
        public readonly Ability Ability;
        public AbilityUnequippedEvent(IUnit unit, AbilitySlot slot, Ability ability)
        {
            Unit = unit;
            Slot = slot;
            Ability = ability;
        }
    }

    public readonly struct CooldownStartedEvent : ICombatEvent
    {
        public readonly IUnit Unit;
        public readonly Ability Ability;
        public readonly float Duration;
        public CooldownStartedEvent(IUnit unit, Ability ability, float duration)
        {
            Unit = unit;
            Ability = ability;
            Duration = duration;
        }
    }

    public readonly struct CooldownEndedEvent : ICombatEvent
    {
        public readonly IUnit Unit;
        public readonly Ability Ability;
        public CooldownEndedEvent(IUnit unit, Ability ability)
        {
            Unit = unit;
            Ability = ability;
        }
    }

    public readonly struct ChargesChangedEvent : ICombatEvent
    {
        public readonly IUnit Unit;
        public readonly Ability Ability;
        public readonly int Charges;
        public readonly int MaxCharges;
        public ChargesChangedEvent(IUnit unit, Ability ability, int charges, int maxCharges)
        {
            Unit = unit;
            Ability = ability;
            Charges = charges;
            MaxCharges = maxCharges;
        }
    }

    public readonly struct AmmoChangedEvent : ICombatEvent
    {
        public readonly IUnit Unit;
        public readonly Ability Ability;
        public readonly int Current;
        public readonly int Capacity;
        public AmmoChangedEvent(IUnit unit, Ability ability, int current, int capacity)
        {
            Unit = unit;
            Ability = ability;
            Current = current;
            Capacity = capacity;
        }
    }

    public readonly struct ReloadStartedEvent : ICombatEvent
    {
        public readonly IUnit Unit;
        public readonly Ability Ability;
        public readonly float Duration;
        public ReloadStartedEvent(IUnit unit, Ability ability, float duration)
        {
            Unit = unit;
            Ability = ability;
            Duration = duration;
        }
    }

    public readonly struct ReloadCompletedEvent : ICombatEvent
    {
        public readonly IUnit Unit;
        public readonly Ability Ability;
        public ReloadCompletedEvent(IUnit unit, Ability ability)
        {
            Unit = unit;
            Ability = ability;
        }
    }
}
