namespace CG.CombatFramework
{
    public interface IHealStep
    {
        public void Process(ref HealCalculation calc);
    }
}
