using System.Collections.Generic;

namespace CG.CombatFramework
{
    public static class HealAbsorbExtensions
    {
        private const int k_MaxAbsorbsPerHeal = 64;

        public static float GetHealAbsorb(this IUnit unit)
        {
            if(unit == null || !unit.TryGet<IStatusEffects>(out var effects)) return 0f;
            var active = effects.Active;
            float total = 0f;
            for(int i = 0; i < active.Count; i++)
            {
                total += RemainingOn(active[i]);
            }
            return total;
        }

        internal static float Absorb(IStatusEffects effects, float heal)
        {
            float absorbed = 0f;
            for(int i = 0; i < k_MaxAbsorbsPerHeal && heal - absorbed > 0f; i++)
            {
                if(!TryFind(effects.Active, out var effect, out var behavior)) break;
                var handle = new StatusEffectHandle(effect);
                absorbed += behavior.Absorb(effect, heal - absorbed);
                if(behavior.RemoveWhenEmpty && handle.IsValid && RemainingOn(effect) <= 0f) effects.Remove(handle, EffectRemoveReason.Expired);
            }
            return absorbed;
        }

        private static float RemainingOn(StatusEffectInstance effect)
        {
            var behaviors = effect.Definition.Behaviors.OrEmpty();
            float total = 0f;
            for(int i = 0; i < behaviors.Length; i++)
            {
                if(behaviors[i] is HealAbsorbBehavior absorb) total += absorb.RemainingOn(effect);
            }
            return total;
        }

        private static bool TryFind(IReadOnlyList<StatusEffectInstance> active, out StatusEffectInstance effect, out HealAbsorbBehavior behavior)
        {
            for(int i = 0; i < active.Count; i++)
            {
                var behaviors = active[i].Definition.Behaviors.OrEmpty();
                for(int j = 0; j < behaviors.Length; j++)
                {
                    if(!(behaviors[j] is HealAbsorbBehavior absorb) || absorb.RemainingOn(active[i]) <= 0f) continue;
                    effect = active[i];
                    behavior = absorb;
                    return true;
                }
            }
            effect = null;
            behavior = null;
            return false;
        }
    }
}
