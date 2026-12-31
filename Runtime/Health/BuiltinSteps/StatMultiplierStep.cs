using UnityEngine;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Shared/Stat Multiplier")]
    [BlockInfo("Multiplies the amount by a stat on the attacker or healer and a stat on the target. A stat that isn't set, or that the unit doesn't have, counts as 1.", Example = "A wounded target with 0.5 Healing Received only gets half of every heal")]
    public sealed class StatMultiplierStep : IPipelineStep
    {
        [SerializeField, Tooltip("Attacker's or healer's multiplier. 1.2 = +20%. Give the stat a Default Value of 1")]
        private StatType sourceStat;
        [SerializeField, Tooltip("Target's multiplier. 0.5 = half. Give the stat a Default Value of 1")]
        private StatType targetStat;

        public void Process(ref HealthCalculation calc)
        {
            float source = Mathf.Max(0f, calc.Context.SourceUnit.GetStat(sourceStat, 1f));
            float target = Mathf.Max(0f, calc.TargetUnit.GetStat(targetStat, 1f));
            calc.Amount *= source * target;
        }
    }
}
