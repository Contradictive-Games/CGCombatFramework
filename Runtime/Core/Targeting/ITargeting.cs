namespace CG.CombatFramework
{
    public interface ITargeting
    {
    public void FindTargets(in DeliveryContext ctx, HitCollector results);
    }
}