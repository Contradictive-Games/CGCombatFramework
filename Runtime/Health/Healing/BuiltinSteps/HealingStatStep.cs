using UnityEngine;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Healing Stats")]
    [BlockInfo("Multiples the heal by the healer's healing done stat and the target's healing received stat. A unit without the stat counts as 1",
    Example = "A wounded target with 0.5 healing received only ets half of every heal")]
    public sealed class HealingStatsStep : IHealStep
    {
        [SerializeField, Tooltip("Healer's multiplier. 1.2 = +20%")]
        private StatType healingDoneStat;
        [SerializeField, Tooltip("Target's multiuplier. 0.5 = half")]
        private StatType healingReceivedStat;

        public void Process(ref HealCalculation calc)
        {
            float done = Mathf.Max(0f, calc.Request.Context.SourceUnit.GetStat(healingDoneStat, 1f));
            float receieved = Mathf.Max(0f, calc.TargetUnit.GetStat(healingReceivedStat, 1f));
            calc.Amount *= done * receieved;
        }
    }
}
