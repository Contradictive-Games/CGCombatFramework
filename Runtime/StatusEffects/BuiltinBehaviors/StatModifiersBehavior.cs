using System;
using System.Collections.Generic;
using UnityEngine;

namespace CG.CombatFramework
{
    [Serializable, TypeMenu("Stat Modifiers")]
    [BlockInfo("Adds stat modifiers to the host while the effect is active, optionally multiplied by stacks.", Example = "War Cry: +20% Damage Multiplier for 8s")]
    public sealed class StatModifiersBehavior : IStatusEffectBehavior
    {
        [Serializable]
        internal struct Entry
        {
            public StatType Stat;
            public float Value;
            public StatModifierType Type;
            public bool PerStack;
        }

        [SerializeField] private Entry[] modifiers = Array.Empty<Entry>();

        private Dictionary<StatusEffectInstance, StatModifier[]> applied;
        private Dictionary<StatusEffectInstance, StatModifier[]> Applied => applied ??= new();

        public void OnApplied(StatusEffectInstance effect)
        {
            if(!effect.Host.TryGet<IStatProvider>(out var stats)) return;
            var added = new StatModifier[modifiers.Length];
            Applied[effect] = added;
            for(int i = 0 ; i < modifiers.Length; i++)
            {
                var entry = modifiers[i];
                if(entry.Stat == null) continue;
                added[i] = new StatModifier(ValueOf(in entry, effect), entry.Type, effect);
                stats.GetOrCreate(entry.Stat).AddModifier(added[i]);
            }
        }


        public void OnStacksChanged(StatusEffectInstance effect, int previousStacks)
        {
            if(!Applied.TryGetValue(effect, out var added) || !effect.Host.TryGet<IStatProvider>(out var stats)) return;
            for(int i = 0; i < added.Length; i++)
            {
                var entry = modifiers[i];
                if(added[i] == null || !entry.PerStack) continue;
                stats.GetOrCreate(entry.Stat).TrySetModifierValue(added[i], ValueOf(in entry, effect));
            }
        }


        public void OnRemoved(StatusEffectInstance effect, EffectRemoveReason reason)
        {
            if(!Applied.Remove(effect, out var added) || !effect.Host.TryGet<IStatProvider>(out var stats)) return;
            for(int i = 0; i < added.Length; i++)
            {
                if(added[i] != null) stats.GetOrCreate(modifiers[i].Stat).TryRemoveModifier(added[i]);
            }
        }


        private static float ValueOf(in Entry entry, StatusEffectInstance effect)
        {
            return entry.PerStack ? entry.Value * effect.Stacks : entry.Value;
        }
    }
}
