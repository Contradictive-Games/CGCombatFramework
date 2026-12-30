using UnityEngine;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Defender/Evade")]
    [BlockInfo("Rolls the defender's evade chance stat, up to Cap. On success the hit is cancelled as Evaded. Periodic damage can be left out.", Example = "A rogue with 0.3 evade dodges about 3 attacks in 10")]
    public sealed class EvadeStep : IDamageStep
    {
        [SerializeField, Tooltip("Chance stat to check against, 0 - 1")] private StatType evadeChance;
        [SerializeField, Range(0f, 1f), Tooltip("Highest chance allowed no matter stat stacks")] private float cap = 0.75f;
        [SerializeField, Tooltip("If periodic effects can't be evaded")] private bool ignorePeriodic = true;
        [SerializeField, Tooltip("Attackers holding this tag can't be evaded")] private CombatTag bypassTag;

        public void Process(ref DamageCalculation calc)
        {
            if (evadeChance == null || calc.Request.Has(DamageFlags.CannotEvade)) return;
            if (ignorePeriodic && calc.Request.Has(DamageFlags.Periodic)) return;
            var source = calc.Request.Context.SourceUnit;
            if(bypassTag != null && source != null && source.Tags.Has(bypassTag)) return;
            float chance = Mathf.Min(calc.TargetUnit.GetStat(evadeChance), cap);
            if (calc.Request.Context.Random.Roll(chance)) calc.Cancel(HitResult.Evaded);
        }
    }
}
