using System;
using System.Reflection;
using UnityEngine;

namespace CG.CombatFramework.Editor
{
    internal static class StudioTemplates
    {
        private const BindingFlags k_Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        public static readonly StudioTemplate[] Abilities =
        {
            new StudioTemplate("Pistol", asset => Ability(asset, new SemiAutoFire(),
                Gates(Cooldown(0.25f), Ammo(12, 1.2f)),
                Deliver(Hostile(Raycast(40f, 0f), Damage(12f))))),

            new StudioTemplate("Assault Rifle", asset => Ability(asset, new FullAutoFire(),
                Gates(Cooldown(0.1f), Ammo(30, 2f)),
                Deliver(Hostile(Raycast(60f, 2f), Damage(8f))))),

            new StudioTemplate("Burst Rifle", asset => Ability(asset, Make<BurstFire>(("shots", 3), ("interval", 0.08f)),
                Gates(Cooldown(0.45f), Ammo(24, 2f)),
                Deliver(Hostile(Raycast(50f, 1f), Damage(9f))))),

            new StudioTemplate("Shotgun", asset => Ability(asset, new SemiAutoFire(),
                Gates(Cooldown(0.8f), Ammo(6, 2.2f)),
                Deliver(Make<RepeatDelivery>(("count", 8), ("deliveries", Deliver(Hostile(Raycast(18f, 8f), Damage(6f, DamageFlags.None, new DistanceFalloffScaler())))))))),

            new StudioTemplate("Grenade Launcher", asset => Ability(asset, new SemiAutoFire(),
                Gates(Cooldown(1f), Ammo(4, 2.5f)),
                Deliver(Make<ProjectileDelivery>(
                    ("speed", 16f),
                    ("lifetime", 4f),
                    ("gravity", 9.81f),
                    ("arcToAimPoint", true),
                    ("onStop", Deliver(Hostile(Make<SphereTargeting>(("radius", 4f)), Damage(35f, DamageFlags.None, Falloff(1f, 4f))))))))),

            new StudioTemplate("Melee Swing", asset => Ability(asset, new SemiAutoFire(),
                Gates(Cooldown(0.6f)),
                Deliver(Hostile(Make<ConeTargeting>(("angle", 100f), ("range", 2.5f)), Damage(20f), Make<KnockbackAction>(("force", new ScalableValue(6f))))))),

            new StudioTemplate("Heal", asset => Ability(asset, new SemiAutoFire(),
                Gates(Cooldown(4f), Make<ResourceCostGate>(("cost", new ScalableValue(25f)))),
                Deliver(Hit(Make<UnitTargeting>(("subject", Subject.Source)), Make<HealAction>(("amount", new ScalableValue(30f))))))),

            new StudioTemplate("Channel Beam", asset => Ability(asset, Make<ChannelFire>(("pulseInterval", 0.2f), ("maxDuration", 3f)),
                Gates(Cooldown(5f)),
                Deliver(Hostile(Raycast(20f, 0f), Damage(4f)))))
        };

        public static readonly StudioTemplate[] Effects =
        {
            new StudioTemplate("Damage Over Time", asset => Effect(asset, 5f, 1f, EffectStackingMode.Refresh, 1,
                When(ActionEvent.Tick, Damage(4f, DamageFlags.Periodic)))),

            new StudioTemplate("Stacking Poison", asset => Effect(asset, 6f, 1f, EffectStackingMode.Independent, 5,
                When(ActionEvent.Tick, Damage(2f, DamageFlags.Periodic, new StacksScaler())))),

            new StudioTemplate("Regeneration", asset => Effect(asset, 10f, 1f, EffectStackingMode.Refresh, 1,
                When(ActionEvent.Tick, Make<HealAction>(("amount", new ScalableValue(5f)), ("flags", HealFlags.Periodic))))),

            new StudioTemplate("Heal Absorb", asset => Effect(asset, 10f, 0f, EffectStackingMode.Refresh, 1,
                Make<HealAbsorbBehavior>(("amount", new ScalableValue(50f))))),

            new StudioTemplate("Mark", asset => Effect(asset, 8f, 0f, EffectStackingMode.Refresh, 1,
                Make<DamageModifierBehavior>(("multiplier", 1.3f), ("against", ModifierAgainst.Applier)))),

            new StudioTemplate("Empowered Attack", asset => Effect(asset, 8f, 0f, EffectStackingMode.Refresh, 1,
                Make<EmpowerNextBehavior>(("multiplier", 1.5f)))),

            new StudioTemplate("Cheat Death", asset => Effect(asset, 0f, 0f, EffectStackingMode.Refresh, 1,
                Make<DeathSaveBehavior>(("healTo", 0.1f), ("cooldown", 40f)))),

            new StudioTemplate("Stat Buff", asset => Effect(asset, 8f, 0f, EffectStackingMode.Refresh, 1,
                new StatModifiersBehavior())),

            new StudioTemplate("Delayed Explosion", asset => Effect(asset, 3f, 0f, EffectStackingMode.Refresh, 1,
                When(ActionEvent.Expired, Make<DeliverAction>(
                    ("deliverFrom", DeliverFrom.Target),
                    ("deliveries", Deliver(Hostile(Make<SphereTargeting>(("radius", 4f)), Damage(30f)))))))),

            new StudioTemplate("Thorns", asset => Effect(asset, 0f, 0f, EffectStackingMode.Refresh, 1,
                Make<OnDamageTakenTrigger>(("actions", Then(Damage(5f)))))),

            new StudioTemplate("Lifesteal", asset => Effect(asset, 0f, 0f, EffectStackingMode.Refresh, 1,
                Make<OnDamageDealtTrigger>(("actions", Then(Make<HealAction>(
                    ("subject", Subject.Source),
                    ("amount", new ScalableValue(0.2f) { Scalers = new IValueScaler[] { new TriggeredAmountScaler() } }))))))),
        };

        public static readonly StudioTemplate[] Pipelines =
        {
            new StudioTemplate("Standard", asset => Pipeline(asset, Heals(
                    new ImmuneWithTagStep(),
                    new StatMultiplierStep(),
                    new CritStrikeStep(),
                    new HealAbsorbStep()),
                new FriendlyFireStep(),
                new ImmuneWithTagStep(),
                new EvadeStep(),
                new StatusModifierStep(),
                new CritStrikeStep(),
                new HitboxMultiplierStep(),
                new ArmorStep(),
                new DamageResistanceStep(),
                new FlatReductionStep(),
                new ShieldAbsorbStep(),
                new MinimumDamageStep(),
                new DeathSaveStep())),

            new StudioTemplate("Arcade", asset => Pipeline(asset, Heals(),
                new FriendlyFireStep(),
                new HitboxMultiplierStep(),
                new MinimumDamageStep()))
        };

        private static void Ability(ScriptableObject asset, IFireMode mode, IFireGate[] gates, IDelivery[] deliveries)
        {
            var ability = (AbilityDefinition)asset;
            ability.Mode = mode;
            ability.Gates = gates;
            ability.Deliveries = deliveries;
        }

        private static void Effect(ScriptableObject asset, float duration, float tickInterval, EffectStackingMode stacking, int maxStacks, params IStatusEffectBehavior[] behaviors)
        {
            var effect = (StatusEffectDefinition)asset;
            effect.Duration = duration;
            effect.TickInterval = tickInterval;
            effect.Stacking = stacking;
            effect.MaxStacks = maxStacks;
            effect.Behaviors = behaviors;
        }

        private static void Pipeline(ScriptableObject asset, IHealStep[] heals, params IDamageStep[] damage)
        {
            var pipeline = (HealthPipeline)asset;
            pipeline.DamageSteps = damage;
            pipeline.HealSteps = heals;
        }

        private static IHealStep[] Heals(params IHealStep[] steps) => steps;
        private static IFireGate[] Gates(params IFireGate[] gates) => gates;
        private static IDelivery[] Deliver(params IDelivery[] deliveries) => deliveries;
        private static IAction[] Then(params IAction[] actions) => actions;

        private static CooldownGate Cooldown(float seconds) => Make<CooldownGate>(("seconds", seconds));
        private static AmmoGate Ammo(int magazine, float reload) => Make<AmmoGate>(("magazineSize", magazine), ("reloadSeconds", reload));
        private static RaycastTargeting Raycast(float range, float spread) => Make<RaycastTargeting>(("range", range), ("spreadDegrees", spread));
        private static ActionsBehavior When(ActionEvent when, params IAction[] actions) => Make<ActionsBehavior>(("when", when), ("actions", actions));

        private static DistanceFalloffScaler Falloff(float start, float end)
        {
            return Make<DistanceFalloffScaler>(("measureFrom", FallOffFrom.TargetingOrigin), ("start", start), ("end", end));
        }

        private static DamageAction Damage(float amount, DamageFlags flags = DamageFlags.None, params IValueScaler[] scalers)
        {
            return Make<DamageAction>(("amount", new ScalableValue(amount) { Scalers = scalers }), ("flags", flags));
        }

        private static HitDelivery Hostile(ITargeting targeting, params IAction[] actions)
        {
            return Make<HitDelivery>(("targeting", targeting), ("filters", new ICondition[] { new RelationCondition() }), ("actions", actions));
        }

        private static HitDelivery Hit(ITargeting targeting, params IAction[] actions)
        {
            return Make<HitDelivery>(("targeting", targeting), ("actions", actions));
        }

        internal static T Make<T>(params (string field, object value)[] values) where T : new()
        {
            var block = new T();
            foreach(var (field, value) in values)
            {
                Set(block, field, value);
            }
            return block;
        }

        internal static void Set(object target, string name, object value)
        {
            for(var type = target.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(name, k_Fields);
                if(field == null) continue;
                bool convert = value is IConvertible && !field.FieldType.IsEnum && !field.FieldType.IsInstanceOfType(value);
                field.SetValue(target, convert ? Convert.ChangeType(value, field.FieldType) : value);
                return;
            }
            throw new MissingFieldException(target.GetType().Name, name);
        }
    }
}
