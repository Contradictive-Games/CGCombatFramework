namespace CG.CombatFramework
{
    public static class Deliveries
    {
        public static void DeliverAll(this IDelivery[] deliveries, in DeliveryContext ctx)
        {
            if(deliveries == null) return;
            for (int i = 0; i < deliveries.Length; i++)
            {
                deliveries[i]?.Deliver(in ctx);
            }
        }
    }
}
