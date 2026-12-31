namespace CG.CombatFramework
{
    public interface IHealStep : IPipelineStep
    {
        public void Process(ref HealCalculation calc);
    }
}
