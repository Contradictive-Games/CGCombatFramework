using System;
using System.Collections.Generic;

namespace CG.CombatFramework
{
    public sealed class Ability : IFireControl, ITickable
    {
        private readonly IFireModeState mode;
        private readonly IGateState[] gates;
        private FiringPhase announced;
        private float phaseElapsed;
        private bool charged;
        private EmpowerNextBehavior empower;
        private bool empowerTaken;

        public AbilityDefinition Definition { get; }
        public IUnit Owner { get; }
        public FiringPhase Phase => mode.Phase;
        public float Progress01 => mode.Progress01;
        public bool IsReady => CheckReady(false);
        public bool IsBlocked => HasAnyTag(Definition.BlockedBy) || HasAnyTag(LoadoutBlockedBy);
        public IReadOnlyList<IGateState> Gates => gates;

        internal CombatTag[] LoadoutBlockedBy { get; set; }


        public Ability(AbilityDefinition definition, IUnit owner)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            Definition = definition;
            Owner = owner;
            mode = (definition.Mode ?? new SemiAutoFire()).CreateState();

            var source = definition.Gates.OrEmpty();
            int count = 0;
            for(int i = 0; i <source.Length; i++)
            {
                if(source[i] != null) count++;
            }
            gates = new IGateState[count];
            for(int i = 0, j = 0; i < source.Length; i++)
            {
                if(source[i] != null) gates[j++] = source[i].CreateState(this);
            }
        }

        public void Press()
        {
            if (CombatServices.IsPaused || !Owner.IsAlive) return;
            if(mode.Phase == FiringPhase.Idle) empowerTaken = false;
            mode.Press(this);
            AfterMode();
            InterruptIfBlocked();
        }

        public void Release()
        {
            mode.Release(this);
            AfterMode();
        }

        public void Cancel()
        {
            mode.Cancel(this);
            AfterMode();
        }

        public void Interrupt()
        {
            if(mode.Phase == FiringPhase.Idle) return;
            mode.Interrupt(this);
            AfterMode(true);
        }

        internal void InterruptIfBlocked()
        {
            if(mode.Phase is FiringPhase.Charging or FiringPhase.Channeling or FiringPhase.Bursting && IsBlocked) Interrupt();
        }

        public void Tick(float deltaTime)
        {
            for (int i = 0; i < gates.Length; i++)
            {
                gates[i].Tick(deltaTime);
            }
            if (mode.Phase != FiringPhase.Idle) phaseElapsed += deltaTime;
            mode.Tick(this, deltaTime);
            AfterMode();

            if (charged || mode.Phase != FiringPhase.Charging || mode.Progress01 < 1f) return;
            charged = true;
            GameEvents.Raise(Owner, new AbilityChargedEvent(Owner, this));
        }

        public void Reset()
        {
            Cancel();
            for (int i = 0; i < gates.Length; i++)
            {
                gates[i].Reset();
            }
        }


        public bool CheckReady(bool raiseBlocked)
        {
            var reason = FireBlockReason.None;
            if (CombatServices.IsPaused) reason = FireBlockReason.Paused;
            else if (!Owner.IsAlive) reason = FireBlockReason.Dead;
            else if (IsBlocked) reason = FireBlockReason.Blocked;
            else
            {
                for (int i = 0; i < gates.Length; i++)
                {
                    if(gates[i].IsReady(out var gateReason)) continue;
                    reason = gateReason == FireBlockReason.None ? FireBlockReason.Condition : gateReason;
                    break;
                }
            }

            if (reason == FireBlockReason.None) return true;
            if (raiseBlocked)
            {
                GameEvents.Raise(Owner, new FireBlockedEvent(Owner, this, reason));
            }
            return false;
        }


        public bool TryFire(float power = 1f, bool silent = false)
        {
            if (!CheckReady(!silent)) return false;
            CommitGates();
            DeliverWithoutGates(power);
            return true;
        }


        public void CommitGates()
        {
            for (int i = 0; i < gates.Length; i++)
            {
                gates[i].Commit();
            }
        }


        public void DeliverWithoutGates(float power = 1f)
        {
            if(!empowerTaken || !(mode.Phase is FiringPhase.Bursting or FiringPhase.Channeling))
            {
                empowerTaken = true;
                empower = EmpowerNextBehavior.Take(Owner, Definition);
            }
            var ctx = DeliveryContext.FromUnit(Owner, Definition, power, null, empower);
            var deliveries = Definition.Deliveries.OrEmpty();
            for (int i = 0; i < deliveries.Length; i++)
            {
                deliveries[i]?.Deliver(in ctx);
            }

            GameEvents.Raise(Owner, new FiredEvent(Owner, this, power));
        }

        public bool TryGetGate<T>(out T gate) where T : class
        {
            for (int i = 0; i < gates.Length; i++)
            {
                if (gates[i] is T match)
                {
                    gate = match;
                    return true;
                }
            }
            gate = null;
            return false;
        }

        private bool HasAnyTag(CombatTag[] tags) => tags != null && tags.Length > 0 && Owner.Tags.HasAny(tags);

        private void AfterMode(bool interrupted = false)
        {
            var before = announced;
            var current = mode.Phase;
            if (current == before) return;
            announced = current;
            var reason = before == FiringPhase.Idle ? FiringEndReason.None : interrupted ? FiringEndReason.Interrupted : mode.EndReason;
            float elapsed = phaseElapsed;
            phaseElapsed = 0f;
            charged = false;
            GameEvents.Raise(Owner, new FiringPhaseChangedEvent(Owner, this, before, current, reason, elapsed));
        }
    }
}
