using System;
using System.Collections.Generic;

namespace CG.CombatFramework
{
    public sealed class StatBlock : IStatProvider
    {
        private readonly List<Stat> stats = new();
        private readonly Dictionary<StatType, float> baseValues = new(ReferenceComparer<StatType>.Instance);
        private readonly IUnit owner;
        private Stat[] bySlot = Array.Empty<Stat>();

        public StatBlock(UnitStatProfile profile, IUnit owner = null)
        {
            this.owner = owner;
            if(profile == null) return;
            for(int i = 0; i < profile.Stats.Length; i++)
            {
                var stat = profile.Stats[i];
                if(stat.Type == null || Find(stat.Type) != null) continue;
                Add(new Stat(stat.Type, stat.BaseValue, owner));
                baseValues.Add(stat.Type, stat.BaseValue);
            }
        }

        public float GetValue(StatType type, float fallback = 0)
        {
            var stat = Find(type);
            return stat != null ? stat.Value : fallback;
        }


        public bool TryGetStat(StatType type, out IStat stat)
        {
            stat = Find(type);
            return stat != null;
        }

        public IStat GetOrCreate(StatType type)
        {
            if(type == null) throw new ArgumentNullException(nameof(type));
            var stat = Find(type);
            if(stat == null)
            {
                stat = new Stat(type, type.DefaultValue, owner);
                Add(stat);
            }
            return stat;
        }

        public int RemoveAllModifiersFromSource(object source)
        {
            int removed = 0;
            for(int i = 0; i < stats.Count; i++)
            {
                removed += stats[i].RemoveAllModifiersFromSource(source);
            }
            return removed;
        }

        public void ResetToProfile()
        {
            for(int i = 0; i < stats.Count; i++)
            {
                var stat = stats[i];
                stat.Reset(baseValues.TryGetValue(stat.Type, out var value) ? value : stat.Type.DefaultValue);
            }
        }

        private Stat Find(StatType type)
        {
            if(type is null) return null;
            int slot = type.Slot;
            return slot < bySlot.Length ? bySlot[slot] : null;
        }

        private void Add(Stat stat)
        {
            int slot = stat.Type.Slot;
            if(slot >= bySlot.Length) Array.Resize(ref bySlot, slot + 1);
            bySlot[slot] = stat;
            stats.Add(stat);
        }
    }
}
