using UnityEngine;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Healer/Critical Heal")]
    [BlockInfo("Rolls the healer's crit chance stat. On a crit the heal is multipled by the crit healing stat (or the default) and marked as a crit",
    Example = "+25% crit chance and 2.0 crit healing: a heal of 40 becomes 80 1 out of 4 times")]
    public sealed class CritHealStep : IHealStep
    {
        [SerializeField, Tooltip("Healer's chance to crit 0 - 1")]
        private StatType critChanceStat;
        [SerializeField, Tooltip("Healer's crit multuiplier. 1.5 = +50%")] private StatType critHealingStat;
        [SerializeField, Min(0f), Tooltip("Used when healer doesn't have the critHealStat (or none is set)")]
        private float defaultCritHealing = 1.5f;
        [SerializeField, Tooltip("If heales flagged Periodic can't crit")] private bool ignorePeriodic = true;

        public void Process(ref HealCalculation calc)
        {
            if(calc.Request.Has(HealFlags.CannotCrit)) return;
            if(ignorePeriodic && calc.Request.Has(HealFlags.Periodic)) return;

            var source = calc.Request.Context.SourceUnit;
            if(!calc.Request.Context.Random.Roll(source.GetStat(critChanceStat))) return;
            calc.IsCrit = true;
            calc.Amount *= source.GetStat(critHealingStat, defaultCritHealing);
        }
    }
}
