using UnityEngine;

namespace CG.CombatFramework
{
    [DefinitionInfo("Heal Pipelines", Group = "Combat", Description = "The steps a heal goes through before it reaches the Health component",
    Color = "#56D364", Icon = "pipeline", Order = -85)]
    [CreateAssetMenu(fileName = "Heal Pipeline", menuName = Globals.k_PACKAGE_NAME + "/Heal Pipeline")]
    public sealed class HealPipeline : ScriptableObject
    {
        [SerializeReference, SelectType] public IHealStep[] Steps = System.Array.Empty<IHealStep>();

        public HealCalculation Run(in HealRequest request, IUnit targetUnit)
        {
            var calc = new HealCalculation(in request, targetUnit);
            var steps = Steps.OrEmpty();
            for(int i = 0; i < steps.Length && !calc.IsBlocked; i++)
            {
                steps[i]?.Process(ref calc);
            }
            calc.Amount = Mathf.Max(0f, calc.Amount);
            return calc;
        }
    }
}
