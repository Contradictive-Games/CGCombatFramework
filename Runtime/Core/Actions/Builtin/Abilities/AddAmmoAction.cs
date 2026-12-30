using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Scripting.APIUpdating;

namespace CG.CombatFramework
{
    [Serializable, TypeMenu("Abilities/Add Ammo")]
    [BlockInfo("Adds rounds to the subject's abilities that have an ammo gate. No slot = every equipped ability, Amount 0 = fill.", Example = "Refund 2 rounds on kill"), MovedFrom(false, sourceClassName: "AddAmmoPayload")]
    public sealed class AddAmmoAction : IAction
    {
        [FormerlySerializedAs("who")]
        [SerializeField, Tooltip("Who will receive this")] private Subject subject = Subject.Source;
        [SerializeField, Tooltip("Empty = every equipped ability with ammo")] private AbilitySlot slot;
        [SerializeField, Tooltip("Rounds added. 0 = fill"), Min(0)] private int amount = 1;

        public void Apply(in ActionContext ctx)
        {
            var unit = ctx.GetUnit(subject);
            if(unit == null || !unit.TryGet<AbilityLoadout>(out var loadout)) return;
            if(slot != null)
            {
                if(loadout.TryGet(slot, out var ability) && ability.TryGetGate<IReloadable>(out var magazine)) magazine.AddAmmo(amount);
                return;
            }

            foreach(var ability in loadout.Abilities)
            {
                if(ability.TryGetGate<IReloadable>(out var magainze)) magainze.AddAmmo(amount);
            }
        }
    }
}
