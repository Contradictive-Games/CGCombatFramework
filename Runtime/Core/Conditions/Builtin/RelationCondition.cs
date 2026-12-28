using UnityEngine;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Relation (hostile, friendly, self)")]
    [BlockInfo("Passes depending on how the source's faction sees the target: hostile, neutral, friendly, self (the source or anything it owns) or unknown.", Example = "Hostile only, as a Delivery filter, so attacks ignore allies")]
    public sealed class RelationCondition : ICondition
    {
        [SerializeField] private bool hostile = true;
        [SerializeField] private bool neutral;
        [SerializeField] private bool friendly;

        [SerializeField, Tooltip("Source unit istel, or anything it owns")] private bool self;
        [SerializeField] private bool unknown;


        public bool Evaluate(in EffectContext ctx)
        {
            var source = ctx.SourceUnit;
            var target = ctx.TargetUnit;
            if (source == null || target == null) return unknown;
            var from = source.Root();
            var to = target.Root();
            if (ReferenceEquals(from, to)) return self;

            switch (Factions.RelationBetweenRoots(from, to))
            {
                case FactionRelation.Hostile: return hostile;
                case FactionRelation.Neutral: return neutral;
                case FactionRelation.Friendly: return friendly;
                default: return unknown;
            }
        }
    }
}