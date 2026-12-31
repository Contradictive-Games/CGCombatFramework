using System;
using System.Collections.Generic;
using UnityEngine;

namespace CG.CombatFramework
{
    [Serializable, TypeMenu("Death Save")]
    [BlockInfo("Stops a hit that would kill the host, sets its health to Heal To and runs the actions. The effect stays, so it can save again after Cooldown. Kill actions can't be saved from. The host's pipeline needs a Death Save step.",
    Example = "Guardian Spirit: a killing blow leaves the host at 10% health, once every 40s")]
    public sealed class DeathSaveBehavior : IStatusEffectBehavior
    {
        [SerializeField, Range(0.01f, 1f), Tooltip("Health after the save, as a share of max. 0.1 = 10%")]
        private float healTo = 0.1f;
        [SerializeField, Min(0f), Tooltip("Seconds before this effect can save again. 0 = saves from every killing hit while the effect lasts")]
        private float cooldown;
        [SerializeReference, SelectType, Tooltip("Runs after the save. Source = whoever applied the effect, Target = host. Triggered Amount is the damage that was stopped")]
        private IAction[] actions = Array.Empty<IAction>();

        private Dictionary<StatusEffectInstance, float> readyAt;
        private Dictionary<StatusEffectInstance, float> ReadyAt => readyAt ??= new();

        public float CooldownRemaining(StatusEffectInstance effect) => ReadyAt.TryGetValue(effect, out float ready) ? Mathf.Max(0f, ready - effect.Elapsed) : 0f;
        public bool IsReady(StatusEffectInstance effect) => CooldownRemaining(effect) <= 0f;

        public void OnRemoved(StatusEffectInstance effect, EffectRemoveReason reason) => ReadyAt.Remove(effect);

        internal void Save(StatusEffectInstance effect, IResource health, float stopped, in ActionContext killer)
        {
            var host = effect.Host;
            var ctx = new ActionContext(effect.SourceUnit, effect.Definition, host, default, effect.Power, effect.Stacks, killer.ProcDepth + 1, null, stopped);
            if(cooldown > 0f) ReadyAt[effect] = effect.Elapsed + cooldown;
            float saved = health.Max * healTo;
            health.Set(saved, saved > health.Current ? ChangeReason.Heal : ChangeReason.Damage, in ctx);
            GameEvents.Raise(host, new StatusEffectTriggeredEvent(host, effect, killer.SourceUnit));
            Actions.ApplyAll(actions, in ctx);
        }
    }
}
