using System.Collections.Generic;

namespace CG.CombatFramework
{
    public interface IStatusEffects
    {
        public IReadOnlyList<StatusEffectInstance> Active { get; }

        public StatusEffectHandle Apply(StatusEffectDefinition definition, IUnit source, int stacks = 1, float power = 1f);

        public bool Remove(StatusEffectHandle handle, EffectRemoveReason reason = EffectRemoveReason.Dispelled);
        public bool RemoveStacks(StatusEffectHandle handle, int count = 1, EffectRemoveReason reason = EffectRemoveReason.Dispelled) => Remove(handle, reason);
        public int RemoveAll(StatusEffectDefinition definition, EffectRemoveReason reason = EffectRemoveReason.Dispelled);
        public int Dispel(CombatTag category, int max = int.MaxValue);

        public bool Has(StatusEffectDefinition definition);
        public int GetStacks(StatusEffectDefinition definition);
    }
}
