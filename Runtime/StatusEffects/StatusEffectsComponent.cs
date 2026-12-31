using System;
using System.Collections.Generic;
using UnityEngine;

namespace CG.CombatFramework
{
    [UnitPart("Status Effects", Description = "Lets effects be applied, with optional innate effects on every spawn.", Color = "#6E7BF2", Icon = "behavior", Order = -60)]
    [DisallowMultipleComponent]
    [AddComponentMenu(Globals.k_PACKAGE_NAME + "/Unit Components/Status Effects Component")]
    public sealed class StatusEffectsComponent : MonoBehaviour, IStatusEffects, IUnitComponent, ITickable, IHealthListener
    {
        [SerializeField, Tooltip("Applied on every spawn with this unit as the source. Good for passives")]
        private StatusEffectDefinition[] innateEffects = Array.Empty<StatusEffectDefinition>();

        private readonly List<StatusEffectInstance> active = new();
        private readonly List<StatusEffectInstance> damageModifiers = new();
        private readonly List<StatusEffectInstance> empowers = new();
        private readonly List<StatusEffectInstance> pendingReturn = new();
        private StatusEffectInstance[] ticked = Array.Empty<StatusEffectInstance>();
        private int tickedCount;
        private bool activeChanged;
        private IUnit owner;
        private IHealth health;
        private int depth;
        private bool spawning;

        public IReadOnlyList<StatusEffectInstance> Active => active;
        internal IReadOnlyList<StatusEffectInstance> DamageModifiers => damageModifiers;
        internal IReadOnlyList<StatusEffectInstance> Empowers => empowers;

        #region IUnitComponent

        void IUnitComponent.Initialize(IUnit owner) => this.owner = owner;

        void IUnitComponent.Bind()
        {
            if (owner.TryGet(out health)) health.AddListener(this);
        }

        void IUnitComponent.Unbind()
        {
            health?.RemoveListener(this);
        }

        void IUnitComponent.OnSpawned(in SpawnData data)
        {
            spawning = true;
            try
            {
                var innate = innateEffects.OrEmpty();
                for (int i = 0; i < innate.Length; i++)
                {
                    Apply(innate[i], owner);
                }
                var starting = data.StartingEffects;
                if (starting != null)
                {
                    for (int i = 0; i < starting.Count; i++)
                    {
                        Apply(starting[i], owner);
                    }
                }
            }
            finally
            {
                spawning = false;
            }
        }

        void IUnitComponent.OnDespawned(DespawnReason reason) => RemoveWhere(EffectRemoveReason.Despawned, null);

        #endregion


        public StatusEffectHandle Apply(StatusEffectDefinition definition, IUnit source, int stacks = 1, float power = 1f)
        {
            if (definition == null || stacks < 1 || !owner.IsSpawned) return default;
            if (!spawning && !owner.IsAlive) return default;
            if (owner.Tags.HasAny(definition.BlockedBy)) return default;

            depth++;
            try
            {
                var existing = Find(definition, source);
                if (existing != null)
                {
                    int previous = existing.Restack(stacks, power);
                    if (existing.Stacks != previous) existing.NotifyStacksChanged(previous);
                    if (existing.IsActive) existing.NotifyReapplied(previous);
                    if (!existing.IsActive) return default;
                    RaiseApplied(existing, previous);
                    return new StatusEffectHandle(existing);
                }

                var instance = StatusEffectPool.Rent();
                instance.Begin(definition, owner, source, stacks, power);
                active.Add(instance);
                activeChanged = true;
                if (definition.ModifiesDamage) damageModifiers.Add(instance);
                if (definition.EmpowersAttacks) empowers.Add(instance);

                var tags = definition.GrantedTags.OrEmpty();
                for (int i = 0; i < tags.Length; i++) owner.Tags.Add(tags[i]);

                instance.NotifyApplied();
                if (!instance.IsActive) return default;
                RaiseApplied(instance, 0);
                return new StatusEffectHandle(instance);
            }
            finally
            {
                Exit();
            }
        }

        public bool Remove(StatusEffectHandle handle, EffectRemoveReason reason = EffectRemoveReason.Dispelled)
        {
            var instance = handle.Get();
            if (instance == null || !ReferenceEquals(instance.Host, owner)) return false;
            depth++;
            try
            {
                RemoveInternal(instance, reason);
            }
            finally
            {
                Exit();
            }
            return true;
        }

        public bool RemoveStacks(StatusEffectHandle handle, int count = 1, EffectRemoveReason reason = EffectRemoveReason.Dispelled)
        {
            var instance = handle.Get();
            if(instance == null || count < 1 || !ReferenceEquals(instance.Host, owner)) return false;
            if(count >= instance.Stacks) return Remove(handle, reason);
            depth++;
            try
            {
                instance.NotifyStacksChanged(instance.Unstack(count));
            }
            finally
            {
                Exit();
            }
            return true;
        }
        public int RemoveAll(StatusEffectDefinition definition, EffectRemoveReason reason = EffectRemoveReason.Dispelled)
        {
            return definition != null ? RemoveWhere(reason, definition) : 0;
        }

        public int Dispel(CombatTag category, int max = int.MaxValue)
        {
            if (category == null || max <= 0) return 0;
            int removed = 0;
            depth++;
            try
            {
                for (int i = active.Count - 1; i >= 0 && removed < max; i--)
                {
                    if (i >= active.Count) continue;
                    if (!active[i].Definition.HasCategory(category)) continue;
                    RemoveInternal(active[i], EffectRemoveReason.Dispelled);
                    removed++;
                }
            }
            finally
            {
                Exit();
            }
            return removed;
        }

        public bool Has(StatusEffectDefinition deifnition)
        {
            for (int i = 0; i < active.Count; i++)
            {
                if (ReferenceEquals(active[i].Definition, deifnition)) return true;
            }
            return false;
        }

        public int GetStacks(StatusEffectDefinition definition)
        {
            int total = 0;
            for (int i = 0; i < active.Count; i++)
            {
                if (ReferenceEquals(active[i].Definition, definition)) total += active[i].Stacks;
            }
            return total;
        }

        public void Tick(float deltaTime)
        {
            using var sample = CombatProfiler.StatusEffects.Auto();


            if (active.Count == 0) return;
            depth++;

            try
            {
                if (activeChanged) RefreshTicked();
                for (int i = 0; i < tickedCount; i++)
                {
                    var effect = ticked[i];
                    if (effect.IsActive && effect.Advance(deltaTime)) RemoveInternal(effect, EffectRemoveReason.Expired);
                }
            }
            finally
            {
                Exit();
            }
        }

        private void RefreshTicked()
        {
            activeChanged = false;
            int count = active.Count;
            if (ticked.Length < count) ticked = new StatusEffectInstance[Mathf.Max(count, ticked.Length * 2)];
            else if (count < tickedCount) Array.Clear(ticked, count, tickedCount - count);
            active.CopyTo(ticked);
            tickedCount = count;
        }

        void IHealthListener.OnDied(in DiedEvent evt) => RemoveWhere(EffectRemoveReason.Died, null);

        private int RemoveWhere(EffectRemoveReason reason, StatusEffectDefinition definition)
        {
            int removed = 0;
            depth++;
            try
            {
                for (int i = active.Count - 1; i >= 0; i--)
                {
                    if (i >= active.Count) continue;
                    var effect = active[i];
                    if (definition != null && effect.Definition != definition) continue;
                    if (reason == EffectRemoveReason.Died && effect.Definition.KeepOnDeath) continue;
                    RemoveInternal(effect, reason);
                    removed++;
                }
            }
            finally
            {
                Exit();
            }

            return removed;
        }

        private void RemoveInternal(StatusEffectInstance effect, EffectRemoveReason reason)
        {
            if (!effect.IsActive) return;
            active.Remove(effect);
            activeChanged = true;
            damageModifiers.Remove(effect);
            empowers.Remove(effect);
            var tags = effect.Definition.GrantedTags.OrEmpty();
            for (int i = 0; i < tags.Length; i++)
            {
                owner.Tags.Remove(tags[i]);
            }

            effect.End(reason);
            GameEvents.Raise(owner, new StatusEffectRemovedEvent(owner, effect, reason));
            pendingReturn.Add(effect);
        }

        private StatusEffectInstance Find(StatusEffectDefinition definition, IUnit source)
        {
            for (int i = 0; i < active.Count; i++)
            {
                var effect = active[i];
                if (!ReferenceEquals(effect.Definition, definition)) continue;
                if (!definition.StackPerSource || ReferenceEquals(effect.Source.Unit, source)) return effect;
            }
            return null;
        }


        private void RaiseApplied(StatusEffectInstance effect, int previousStacks)
        {
            GameEvents.Raise(owner, new StatusEffectAppliedEvent(owner, effect, previousStacks));
        }

        private void Exit()
        {
            if (--depth > 0 || pendingReturn.Count == 0) return;
            for (int i = 0; i < pendingReturn.Count; i++)
            {
                StatusEffectPool.Return(pendingReturn[i]);
            }
            pendingReturn.Clear();
        }
    }
}
