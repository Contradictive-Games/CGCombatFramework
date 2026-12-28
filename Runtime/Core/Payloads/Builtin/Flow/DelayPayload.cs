using System;
using UnityEngine;

namespace CG.CombatFramework
{
    [Serializable, TypeMenu("Flow/Delay")]
    [BlockInfo("Runs its payloads after Delay seconds of combat time. Pauses with combat.", Example = "An explosion 2s after the hit")]
    public sealed class DelayPayload : IPayload
    {
        [SerializeField, Min(0f), Tooltip("Delay in seconds")]
        private float delay = 1f;
        [SerializeField, Tooltip("Cancelled if the source dies or despawns before delay is up")]
        private bool cancelIfSourceDies;

        [SerializeReference, SelectType]
        private IPayload[] payloads = Array.Empty<IPayload>();

        public void Apply(in EffectContext ctx) => CombatScheduler.Schedule(delay, payloads, in ctx, cancelIfSourceDies);
    }
}
