using UnityEngine;
using UnityEngine.Serialization;

namespace CG.CombatFramework
{
    [DefinitionInfo("Abilities", Group = "Combat", Description = "Weapons and abilities: how they fire, what gates them and what they deliver.", Color = "#39C5CF", Icon = "firemode", Order = -110)]
    [CreateAssetMenu(fileName = "Ability", menuName = Globals.k_PACKAGE_NAME + "/Ability")]
    public sealed class AbilityDefinition : GameDefinition
    {
        protected override string IdPrefix => "ability";

        [Header("Identity")]
        public Sprite Icon;
        public string Description;

        [Header("Firing")]
        [SerializeReference, SelectType] public IFireMode Mode = new SemiAutoFire();
        [SerializeReference, SelectType] public IFireGate[] Gates = System.Array.Empty<IFireGate>();
        [FormerlySerializedAs("Emissions"), SerializeReference, SelectType] public IDelivery[] Deliveries = System.Array.Empty<IDelivery>();

        [Header("While equipped")]
        [Tooltip("Stat modifiers unit has while this is in a loadout slot")]
        public StatModifierDefinition[] EquippedModifiers = System.Array.Empty<StatModifierDefinition>();
    }
}
