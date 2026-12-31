namespace CG.CombatFramework
{
    public interface IHealth
    {
        public IReadonlyResource Resource { get; }

        public bool IsDead { get; }
        public DeathInfo? LastDeath => null;

        public DamageResult ApplyDamage(in DamageRequest request);
        public HealResult ApplyHeal(float amount, in ActionContext ctx);
        public HealResult ApplyHeal(in HealRequest request) => ApplyHeal(request.Amount, in request.Context);

        public void Kill(in ActionContext ctx);
        public void Revive(float normalized = 1f, in ActionContext ctx = default);

        public void AddListener(IHealthListener listener);
        public void RemoveListener(IHealthListener listener);
    }
}
