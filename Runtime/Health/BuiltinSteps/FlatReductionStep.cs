using UnityEngine;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Shared/Flat Reduction")]
    [BlockInfo("Subtracts the target's stat from every hit or heal, never going below 0. Damage and heals over time can be left out.", Example = "3 Toughness turns a 10 hit into 7 and a 2 hit into 0")]
    public sealed class FlatReductionStep : IPipelineStep
    {
        [SerializeField, Tooltip("Target stat subtracted from every hit or heal")]
        private StatType reduction;
        [SerializeField, Tooltip("If periodic effects ignore this step")]
        private bool ignorePeriodic = true;

        public void Process(ref HealthCalculation calc)
        {
            if(reduction == null || (ignorePeriodic && calc.IsPeriodic)) return;
            calc.Amount = Mathf.Max(0f, calc.Amount - calc.TargetUnit.GetStat(reduction));
        }
    }
}
