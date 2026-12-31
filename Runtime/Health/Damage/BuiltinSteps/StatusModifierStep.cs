namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Effects/Status Modifiers")]
    [BlockInfo("Applies Damage Modifier status effects: outgoing ones on the attacker and incoming ones on the defender. Goes before crit and armor",
    Example = "A 1.2 buff on the attacker and a 1.5 mark on the defender turn a 10 damage hit into 18 damage")]
    public sealed class StatusModifierStep : IDamageStep
    {
        public void Process(ref DamageCalculation calc)
        {
            var empower = calc.Request.Context.Empower;
            if(empower != null) calc.Amount *= empower.Multiplier;
            Apply(calc.Request.Context.SourceUnit, DamageSide.Outgoing, ref calc);
            Apply(calc.TargetUnit, DamageSide.Incoming, ref calc);
        }

        private static void Apply(IUnit host, DamageSide side, ref DamageCalculation calc)
        {
            if(host == null || !host.Find<IStatusEffects>(out var effects)) return;

            var active = effects is StatusEffectsComponent component ? component.DamageModifiers : effects.Active;
            for(int i = 0; i < active.Count; i++)
            {
                var effect = active[i];
                var behaviours = effect.Definition.Behaviors.OrEmpty();
                for(int j = 0; j < behaviours.Length; j++)
                {
                    if(behaviours[j] is DamageModifierBehavior modifierBehavior) calc.Amount *= modifierBehavior.MultiplierFor(effect, side, in calc);
                }
            }
        }
    }
}
