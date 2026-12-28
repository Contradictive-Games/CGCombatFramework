namespace CG.CombatFramework
{
    public enum StatModifierType { Flat, PercentAdd, PercentMult }

    public sealed class StatModifier
    {
        internal float Current;
        public float Value
        {
            get => Current;
            internal set => Current = value;
        }
        public readonly StatModifierType Type;
        public readonly object Source;

        public StatModifier(float value, StatModifierType type, object source)
        {
            Value = value;
            Type = type;
            Source = source;
        }
    }
}
