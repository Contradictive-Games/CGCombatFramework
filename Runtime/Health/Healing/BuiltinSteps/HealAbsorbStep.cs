namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Target/Heal Absorb")]
    [BlockInfo("Lets Heal Absorb status effects on the target soak up the heal, oldest first. Whatever they can't take carries on. Skipped by No Absorb.", Example = "50 heal absorb turns a 60 heal into 10")]
    public sealed class HealAbsorbStep : IHealStep
    {
        public void Process(ref HealCalculation calc)
        {
            if(calc.Amount <= 0f || calc.Request.Has(HealFlags.NoAbsorb)) return;
            if(!calc.TargetUnit.TryGet<IStatusEffects>(out var effects)) return;
            float absorbed = HealAbsorbExtensions.Absorb(effects, calc.Amount);
            calc.Absorbed += absorbed;
            calc.Amount -= absorbed;
        }
    }
}
