using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace CG.CombatFramework
{
    [Serializable, TypeMenu("Flow/Delay")]
    [BlockInfo("Runs its actions after Delay seconds of combat time. Pauses with combat.", Example = "An explosion 2s after the hit"), MovedFrom(false, sourceClassName: "DelayPayload")]
    public sealed class DelayAction : IAction
    {
        [SerializeField, Min(0f), Tooltip("Delay in seconds")]
        private float delay = 1f;
        [SerializeField, Tooltip("Cancelled if the source dies or despawns before delay is up")]
        private bool cancelIfSourceDies;

        [FormerlySerializedAs("payloads"), SerializeReference, SelectType]
        private IAction[] actions = Array.Empty<IAction>();

        public void Apply(in ActionContext ctx) => CombatScheduler.Schedule(delay, actions, in ctx, cancelIfSourceDies);
    }
}
