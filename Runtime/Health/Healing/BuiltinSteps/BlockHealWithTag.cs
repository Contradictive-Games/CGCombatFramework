using UnityEngine;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Target/Block With Tag")]
    [BlockInfo("Blocks the whole heal while the target has the tag",
    Example = "Tag Stat.HealBlock from a curse that stops all healing")]
    public sealed class BlockHealWithTagStep : IHealStep
    {
        [SerializeField, Tooltip("What tag must be present to block the heal")]
        private CombatTag tag;

        public void Process(ref HealCalculation calc)
        {
            if(tag != null && calc.TargetUnit.Tags.Has(tag) && !calc.Request.Flags.HasFlag(HealFlags.CannotBlock)) calc.Block();
        }
    }
}
