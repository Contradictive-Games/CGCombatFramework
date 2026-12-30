namespace CG.CombatFramework
{
    public interface IAction
    {
        public void Apply(in ActionContext ctx);
    }
}
