namespace CG.CombatFramework
{
    [System.Flags]
    public enum HealFlags
    {
        None = 0,
        CannotCrit = 1 << 0,
        Periodic = 1 << 1,
        CannotBlock = 1 << 2,
        NoAbsorb = 1 << 3
    }
}
