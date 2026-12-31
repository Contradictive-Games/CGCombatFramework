namespace CG.CombatFramework
{
    public interface IDamageStep : IPipelineStep
    {
        public void Process(ref DamageCalculation calc);
    }
}
