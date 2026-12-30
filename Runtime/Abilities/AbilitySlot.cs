using UnityEngine;

namespace CG.CombatFramework
{
    [DefinitionInfo("Ability Slots", Group = "Combat", Description = "Named loadout slots that abilities equip into.", Color = "#8B949E", Icon = "slot", Order = -10)]
    [CreateAssetMenu(fileName = "Slot", menuName = Globals.k_PACKAGE_NAME + "/Ability Slot")]
    public sealed class AbilitySlot : GameDefinition
    {
        protected override string IdPrefix => "ability_slot";

    }
}
