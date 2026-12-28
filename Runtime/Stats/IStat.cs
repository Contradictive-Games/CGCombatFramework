namespace CG.CombatFramework
{
    public interface IStat : IReadonlyStat
    {
        public void SetBaseValue(float value);
        public void AddModifier(StatModifier modifier);
        public bool TryRemoveModifier(StatModifier modifier);
        public bool TrySetModifierValue(StatModifier modifier, float value)
        {
            if(!TryRemoveModifier(modifier)) return false;
            modifier.Value = value;
            AddModifier(modifier);
            return true;
        }

        public int RemoveAllModifiersFromSource(object source);
    }
}
