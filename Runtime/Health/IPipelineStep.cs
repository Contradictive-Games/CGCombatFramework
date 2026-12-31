namespace CG.CombatFramework
{
    public interface IPipelineStep : IDamageStep, IHealStep
    {
        public void Process(ref HealthCalculation calc);

        void IDamageStep.Process(ref DamageCalculation calc) => Process(ref calc.Shared);
        void IHealStep.Process(ref HealCalculation calc) => Process(ref calc.Shared);
    }
}
