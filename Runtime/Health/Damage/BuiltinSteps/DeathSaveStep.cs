namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Defender/Death Save")]
    [BlockInfo("Lets a Death Save status effect on the defender stop a hit that would empty its health. The oldest effect that is ready is used. Goes last, so it sees the final damage.",
    Example = "Last step: a 200 hit on a 50 health unit becomes 0, and the effect sets its health to 10%")]
    public sealed class DeathSaveStep : IDamageStep
    {
        public void Process(ref DamageCalculation calc)
        {
            var target = calc.TargetUnit;
            if(calc.Amount <= 0f || !target.TryGet<IHealth>(out var health) || !(health.Resource is IResource resource)) return;
            if(calc.Amount < resource.Current || !target.TryGet<IStatusEffects>(out var effects)) return;

            var active = effects.Active;
            for(int i = 0; i < active.Count; i++)
            {
                var effect = active[i];
                var behaviors = effect.Definition.Behaviors.OrEmpty();
                for(int j = 0; j < behaviors.Length; j++)
                {
                    if(!(behaviors[j] is DeathSaveBehavior save) || !save.IsReady(effect)) continue;
                    float stopped = calc.Amount;
                    calc.Amount = 0f;
                    save.Save(effect, resource, stopped, calc.Request.Context);
                    return;
                }
            }
        }
    }
}
