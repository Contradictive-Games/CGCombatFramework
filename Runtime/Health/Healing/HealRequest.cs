namespace CG.CombatFramework
{
    public readonly struct HealRequest
    {
        public readonly float Amount;
        public readonly ActionContext Context;

        public readonly HealFlags Flags;

        public HealRequest(float amount, in ActionContext ctx, HealFlags flags = HealFlags.None)
        {
            Amount = amount;
            Flags = flags;
            Context =ctx;
        }

        public bool Has(HealFlags flag) => (Flags & flag) != 0;
    }
}
