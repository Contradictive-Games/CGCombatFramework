using UnityEngine;

namespace CG.CombatFramework
{
    [UnitPart("Health", Description = "Takes damage through a damage pipeline and dies when its health pool runs out.", Color = "#F0883E", Icon = "damage", Order = -80)]
    [DisallowMultipleComponent]
    [AddComponentMenu(Globals.k_PACKAGE_NAME + "/Unit Components/Health Component")]
    public sealed class HealthComponent : MonoBehaviour, IHealth, IUnitComponent, IResourceListener
    {
        [Header("Settings")]
        [SerializeField] private ResourceType healthType;
        [SerializeField, Tooltip("Steps for damage and heals. Without one, both are applied as-is. Regen and revive skip it")]
        private HealthPipeline pipeline;
        [SerializeField, Tooltip("Optional. Heals use this pipeline's heal steps instead, so units can share damage steps and heal differently")]
        private HealthPipeline healPipeline;
        [SerializeField, Tooltip("Optional tag granted while dead")] private CombatTag deadTag;


        private readonly ListenerList<IHealthListener> listeners = new();
        private IUnit owner;
        private IResource resource;
        private bool applyingDamage;
        private bool deathPending;

        public IReadonlyResource Resource => resource;
        public bool IsDead { get; private set; }
        public DeathInfo? LastDeath { get; private set; }


#region IUnitComponent

        void IUnitComponent.Initialize(IUnit owner) => this.owner = owner;

        void IUnitComponent.Bind()
        {
            if (!owner.TryGet<IResourceProvider>(out var provider) || !provider.TryGet(healthType, out resource))
            {
                Debug.LogError($"[Unit:HealthComponent] '{owner.DisplayName}' has no '{(healthType ? healthType : "null")}' resource in its profile", this);
                return;
            }

            resource.AddListener(this);
        }

        void IUnitComponent.Unbind()
        {
            resource?.RemoveListener(this);
        }

        void IUnitComponent.OnSpawned(in SpawnData data)
        {
            IsDead = false;
            LastDeath = null;
            applyingDamage = false;
            deathPending = false;
            if (resource != null) resource.RegenPaused = false;
        }

#endregion


        public void AddListener(IHealthListener listener) => listeners.Add(listener);
        public void RemoveListener(IHealthListener listener) => listeners.Remove(listener);

        public DamageResult ApplyDamage(in DamageRequest request)
        {
            using var sample = CombatProfiler.Damage.Auto();

            if (IsDead || resource == null || !owner.IsSpawned) return DamageResult.Ignored(in request);

            var calc = pipeline != null ? pipeline.Run(in request, owner) : new DamageCalculation(in request, owner);

            bool nested = applyingDamage;
            applyingDamage = true;
            float dealt = resource.Remove(calc.Amount, ChangeReason.Damage, request.Context);
            applyingDamage = nested;

            var result = new DamageResult(in request, calc.Result, dealt, calc.Absorbed, calc.Amount - dealt, calc.IsCrit, deathPending);

            var source = request.Context.SourceUnit;
            GameEvents.Raise(owner, new DamageReceivedEvent(owner, source, in result));
            GameEvents.Raise(source, new DamageDealtEvent(source, owner, in result));

            if (deathPending)
            {
                deathPending = false;
                Die(in request.Context, result);
            }
            return result;
        }

        public HealResult ApplyHeal(float amount, in ActionContext ctx) => ApplyHeal(new HealRequest(amount, in ctx));

        public HealResult ApplyHeal(in HealRequest request)
        {
            if(IsDead || resource == null || !owner.IsSpawned || request.Amount <= 0f) return HealResult.Ignored();

            var steps = healPipeline != null ? healPipeline : pipeline;
            var calc = steps != null ? steps.Run(in request, owner) : new HealCalculation(in request, owner);
            if(IsDead) return HealResult.Ignored();
            float healed = resource.Add(calc.Amount, ChangeReason.Heal, request.Context);
            if(healed <= 0f && calc.Absorbed <= 0f && !calc.IsCancelled) return HealResult.Ignored();

            var result = new HealResult(healed, calc.Amount - healed, calc.IsCrit, in request.Context, calc.Absorbed, calc.Result);
            var source = request.Context.SourceUnit;
            GameEvents.Raise(owner, new HealReceivedEvent(owner, source, in result));
            GameEvents.Raise(source, new HealDealtEvent(source, owner, in result));
            return result;
        }


        public void Kill(in ActionContext ctx)
        {
            if (IsDead || resource == null) return;
            if (resource.IsDepleted) Die(in ctx, null);
            else resource.Set(0f, ChangeReason.Damage, in ctx);
        }

        public void Revive(float normalized = 1f, in ActionContext ctx = default)
        {
            if (!IsDead || resource == null) return;
            IsDead = false;
            LastDeath = null;
            resource.RegenPaused = false;
            if (deadTag != null) owner.Tags.Remove(deadTag);
            resource.Set(resource.Max * Mathf.Clamp01(normalized), ChangeReason.Heal, in ctx);

            var revived = new RevivedEvent(owner, ctx.SourceUnit, resource.Current);
            GameEvents.Raise(owner, in revived);
            var items = listeners.Items;
            for (int i = 0; i < items.Length; i++)
            {
                items[i].OnRevived(in revived);
            }
        }

        void IResourceListener.OnResourceDepleted(in ResourceDepletedEvent evt)
        {
            if (applyingDamage)
            {
                deathPending = true;
                return;
            }
            Die(in evt.Source, null);
        }

        private void Die(in ActionContext ctx, DamageResult? finalBlow)
        {
            if (IsDead) return;
            IsDead = true;
            resource.RegenPaused = true;
            if (deadTag != null) owner.Tags.Add(deadTag);

            var info = new DeathInfo(owner, ctx.SourceUnit?.Root(), in ctx, finalBlow);
            LastDeath = info;
            var died = new DiedEvent(in info);
            GameEvents.Raise(owner, in died);
            var items = listeners.Items;
            for (int i = 0; i < items.Length; i++)
            {
                items[i].OnDied(in died);
            }
            if (info.Killer != null && !ReferenceEquals(info.Killer, owner))
            {
                GameEvents.Raise(info.Killer, new KilledUnitEvent(in info));
            }
        }


    }
}
