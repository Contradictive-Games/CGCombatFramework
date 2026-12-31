namespace CG.CombatFramework
{
    [System.Flags]
    public enum HealFlags
    {
        None = 0,
        CannotCrit = 1 << 0,
        Periodic = 1 << 1,
        CannotBlock = 1 << 2, //can't be blocked by the blocking tag
        NoAbsorb = 1 << 3 //will go to health instead of a heal absorb if one is present
    }
}
