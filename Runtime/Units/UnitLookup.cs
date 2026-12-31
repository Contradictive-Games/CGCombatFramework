namespace CG.CombatFramework
{
    public static class UnitLookup
    {
        public static bool Find<T>(this IUnit unit, out T found) where T : class
        {
            return unit is Unit real ? real.TryGet(out found) : unit.TryGet(out found);
        }
    }
}
