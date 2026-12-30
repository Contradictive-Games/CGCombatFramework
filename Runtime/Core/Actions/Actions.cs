namespace CG.CombatFramework
{
    public static class Actions
    {
        public static void ApplyAll(IAction[] actions, in ActionContext ctx)
        {
            if(actions == null) return;
            for(int i = 0; i < actions.Length; i++)
            {
                actions[i]?.Apply(in ctx);
            }
        }
    }
}