using UnityEngine;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Attacker/Hit Chance")]
    [BlockInfo("Rolls the attacker's hit chance stat. On a failed roll the hit is cancelled as Missed. An attacker without the stat always hits.",
    Example = "A blinded attacker with 0.6 (60%) hit chance misses 4/10 attacks")]
    public sealed class HitChanceStep : IDamageStep
    {
        [SerializeField, Tooltip("Attacker's chance to hit 0-1")]
        private StatType hitChanceStat;
        [SerializeField, Tooltip("If periodic effects can't miss")]
        private bool ignorePeriodic = true;


        public void Process(ref DamageCalculation calc)
        {
            if(hitChanceStat == null) return;
            if(ignorePeriodic && calc.Request.Has(DamageFlags.Periodic)) return;
            float chance = calc.Request.Context.SourceUnit.GetStat(hitChanceStat, 1f);
            if(!calc.Request.Context.Random.Roll(chance)) calc.Cancel(HitResult.Missed);
        }
    }
}
