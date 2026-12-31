namespace CG.CombatFramework
{
    public readonly struct HealResult
    {
        public readonly float Healed;
        public readonly float Overheal;
        public readonly float Absorbed;
        public readonly bool IsCrit;
        public readonly HitResult Result;
        public readonly ActionContext Context;

        public HealResult(float healed, float overheal, bool isCrit, in ActionContext ctx, float absorbed = 0f, HitResult result = HitResult.Hit)
        {
            Healed = healed;
            Overheal = overheal;
            Absorbed = absorbed;
            IsCrit = isCrit;
            Result = result;
            Context = ctx;
        }

        public static HealResult Ignored() => new HealResult(0f, 0f, false, default, 0f, HitResult.Immune);
        public bool Landed => Result == HitResult.Hit;
    }
}
