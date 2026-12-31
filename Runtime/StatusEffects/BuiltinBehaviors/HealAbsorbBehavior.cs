using System;
using System.Collections.Generic;
using UnityEngine;

namespace CG.CombatFramework
{
    [Serializable, TypeMenu("Heal Absorb")]
    [BlockInfo("Soaks up healing on the host until the amount runs out. Applying the effect again refills it. The host's pipeline needs a Heal Absorb step.", Example = "Necrotic Wound: the next 200 healing within 10s does nothing")]
    public sealed class HealAbsorbBehavior : IStatusEffectBehavior
    {
        [SerializeField, Tooltip("How much healing is soaked up. Add a Stacks scaler to grow it with stacks")]
        private ScalableValue amount = new(50f);
        [SerializeField, Tooltip("Remove the effect once it is used up. This counts as expiring")]
        private bool removeWhenEmpty = true;

        private Dictionary<StatusEffectInstance, float> remaining;
        private Dictionary<StatusEffectInstance, float> Remaining => remaining ??= new();

        internal bool RemoveWhenEmpty => removeWhenEmpty;

        public float RemainingOn(StatusEffectInstance effect) => Remaining.TryGetValue(effect, out float left) ? left : 0f;

        public void OnApplied(StatusEffectInstance effect) => Set(effect, Full(effect));
        public void OnReapplied(StatusEffectInstance effect, int previousStacks) => Set(effect, Full(effect));

        public void OnStacksChanged(StatusEffectInstance effect, int previousStacks)
        {
            if(effect.Stacks < previousStacks) Set(effect, Mathf.Min(RemainingOn(effect), Full(effect)));
        }

        public void OnRemoved(StatusEffectInstance effect, EffectRemoveReason reason)
        {
            if(!Remaining.Remove(effect, out float left) || left <= 0f) return;
            float current = effect.Host.GetHealAbsorb();
            GameEvents.Raise(effect.Host, new HealAbsorbChangedEvent(effect.Host, effect, current + left, current));
        }

        internal float Absorb(StatusEffectInstance effect, float heal)
        {
            float left = RemainingOn(effect);
            float absorbed = Mathf.Min(left, heal);
            Set(effect, left - absorbed);
            return absorbed;
        }

        private void Set(StatusEffectInstance effect, float value)
        {
            float previous = RemainingOn(effect);
            Remaining[effect] = value;
            if(previous == value) return;
            float current = effect.Host.GetHealAbsorb();
            GameEvents.Raise(effect.Host, new HealAbsorbChangedEvent(effect.Host, effect, current - value + previous, current));
        }

        private float Full(StatusEffectInstance effect) => Mathf.Max(0f, amount.Evaluate(effect.CreateContext()));
    }
}
