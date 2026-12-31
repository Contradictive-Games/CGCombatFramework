using UnityEngine;
using UnityEngine.Serialization;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Shared/Critical Strike")]
    [BlockInfo("Rolls the attacker's or healer's crit chance stat. On a crit the amount is multiplied by the crit multiplier stat (or Default Multiplier) and marked as a crit.", Example = "25% crit chance and a 2.0 multiplier: a 40 hit or heal becomes 80 about one time in four")]
    public sealed class CritStrikeStep : IPipelineStep
    {
        [SerializeField, Tooltip("Attacker's or healer's chance to crit, 0 - 1")] private StatType critChanceStat;
        [FormerlySerializedAs("critDamageStat"), SerializeField, Tooltip("Attacker's or healer's crit multiplier. 1.5 = +50%")] private StatType critMultiplierStat;
        [FormerlySerializedAs("defaultCritDamage"), SerializeField, Tooltip("Used when no multiplier stat is set, or the unit doesn't have it")] private float defaultMultiplier = 1.5f;
        [SerializeField, Tooltip("Units with this tag can't be crit, or be healed by a crit")] private CombatTag noCritTag;
        [SerializeField, Tooltip("If damage and heals over time can't crit")] private bool ignorePeriodic;

        public void Process(ref HealthCalculation calc)
        {
            if(calc.CannotCrit || (ignorePeriodic && calc.IsPeriodic)) return;
            if(noCritTag != null && calc.TargetUnit.Tags.Has(noCritTag)) return;

            var source = calc.Context.SourceUnit;
            bool forced = calc.Context.Empower != null && calc.Context.Empower.ForceCrit;
            if(!forced && !calc.Context.Random.Roll(source.GetStat(critChanceStat))) return;
            calc.IsCrit = true;
            calc.Amount *= source.GetStat(critMultiplierStat, defaultMultiplier);
        }
    }
}
