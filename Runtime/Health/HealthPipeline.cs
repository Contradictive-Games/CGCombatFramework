using UnityEngine;
using UnityEngine.Serialization;

namespace CG.CombatFramework
{
    [DefinitionInfo("Health Pipelines", Group = "Combat", Description = "The steps damage and heals go through before they reach health.", Color = "#DB61A2", Icon = "pipeline", Order = -90)]
    [CreateAssetMenu(fileName = "Health Pipeline", menuName = Globals.k_PACKAGE_NAME + "/Health Pipeline")]
    public sealed class HealthPipeline : ScriptableObject
    {
        [FormerlySerializedAs("Steps"), SerializeReference, SelectType] public IDamageStep[] DamageSteps = System.Array.Empty<IDamageStep>();
        [SerializeReference, SelectType] public IHealStep[] HealSteps = System.Array.Empty<IHealStep>();

        public DamageCalculation Run(in DamageRequest request, IUnit targetUnit)
        {
            var calc = new DamageCalculation(in request, targetUnit);
            var steps = DamageSteps.OrEmpty();
            for(int i = 0; i < steps.Length && !calc.Shared.IsCancelled; i++)
            {
                steps[i]?.Process(ref calc);
            }
            calc.Shared.Amount = Mathf.Max(0f, calc.Shared.Amount);
            return calc;
        }

        public HealCalculation Run(in HealRequest request, IUnit targetUnit)
        {
            var calc = new HealCalculation(in request, targetUnit);
            var steps = HealSteps.OrEmpty();
            for(int i = 0; i < steps.Length && !calc.Shared.IsCancelled; i++)
            {
                steps[i]?.Process(ref calc);
            }
            calc.Shared.Amount = Mathf.Max(0f, calc.Shared.Amount);
            return calc;
        }
    }
}
