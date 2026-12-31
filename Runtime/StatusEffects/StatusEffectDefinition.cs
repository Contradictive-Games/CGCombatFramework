using UnityEngine;

namespace CG.CombatFramework
{
    public enum EffectStackingMode { Refresh, AddDuration, Independent }

    [DefinitionInfo("Status Effects", Group = "Combat", Description = "Buffs, debuffs and damage over time, with stacking, ticks and triggers.", Color = "#6E7BF2", Icon = "behavior", Order = -100)]
    [CreateAssetMenu(fileName = "StatusEffectDefinition", menuName = Globals.k_PACKAGE_NAME + "/Status Effect Definition")]
    public sealed class StatusEffectDefinition : GameDefinition
    {
        protected override string IdPrefix => "effect";

        [Header("Status Effect Settings")]
        public Sprite Icon;
        [TextArea] public string Description;
        [Tooltip("General use, good for ui grouping")]
        public CombatTag[] Categories = System.Array.Empty<CombatTag>();

        [Header("Timing")]
        [Min(0f), Tooltip("Duration in seconds, 0 = permanent until removed")]
        public float Duration = 5f;
        [Min(0f), Tooltip("Seconds between OnTick calls, 0 = no ticks")]
        public float TickInterval = 1f;

        [Header("Stacking")]
        public EffectStackingMode Stacking  = EffectStackingMode.Refresh;
        [Min(1)] public int MaxStacks = 1;
        [Min(0f), Tooltip("For Stacking = AddDuration. Cap on highest duratino allowed, 0 = no cap")]
        public float MaxDuration;
        [Tooltip("If each applier gets their own instance. Two different units can have their effects tick separately and each is credited")]
        public bool StackPerSource;

        [Header("Rules")]
        [Tooltip("Survives death and only ends on despawn/dispel/expiration")]
        public bool KeepOnDeath;
        [Tooltip("Tags given while effect is active")]
        public CombatTag[] GrantedTags = System.Array.Empty<CombatTag>();
        [Tooltip("Effect refused while host has any of these tags")]
        public CombatTag[] BlockedBy = System.Array.Empty<CombatTag>();

        [Header("Behavior")]
        [SerializeReference, SelectType]
        public IStatusEffectBehavior[] Behaviors = System.Array.Empty<IStatusEffectBehavior>();

        public bool IsPermanent => Duration <= 0f;

        [System.NonSerialized] private IStatusEffectBehavior[] sortedFrom;
        [System.NonSerialized] private bool modifiesDamage;
        [System.NonSerialized] private bool empowersAttacks;

        internal bool ModifiesDamage
        {
            get
            {
                SortBehaviors();
                return modifiesDamage;
            }
        }

        internal bool EmpowersAttacks
        {
            get
            {
                SortBehaviors();
                return empowersAttacks;
            }
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            sortedFrom = null;
        }

        private void SortBehaviors()
        {
            if(ReferenceEquals(sortedFrom, Behaviors) && Behaviors != null) return;
            sortedFrom = Behaviors;
            modifiesDamage = false;
            empowersAttacks = false;
            if(Behaviors == null) return;
            for(int i = 0; i < Behaviors.Length; i++)
            {
                if(Behaviors[i] is DamageModifierBehavior) modifiesDamage = true;
                else if(Behaviors[i] is EmpowerNextBehavior) empowersAttacks = true;
            }
        }

        public bool HasCategory(CombatTag category)
        {
            if(category == null || Categories == null || Categories.Length == 0) return false;
            for(int i = 0; i < Categories.Length; i++)
            {
                if(Categories[i] != null && Categories[i].IsOrDescendedFrom(category)) return true;
            }
            return false;
        }
    }
}
