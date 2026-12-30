namespace CG.CombatFramework
{
    public interface IFireControl
    {
        public IUnit Owner { get; }
        public AbilityDefinition Definition { get; }

        public bool CheckReady(bool raiseBlocked);
        public bool TryFire(float power = 1f, bool silent = false);
        public void CommitGates();
        public void DeliverWithoutGates(float power = 1f);
    }
}