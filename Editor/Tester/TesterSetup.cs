using System;
using UnityEngine;

namespace CG.CombatFramework.Editor
{
    internal enum RollMode { Random, AlwaysSucceed, AlwaysFail }

    internal enum TesterMode { Damage, Heal }

    [Serializable]
    internal struct StatValue
    {
        public StatType Stat;
        public float Value;
    }

    [Serializable]
    internal struct ResourceValue
    {
        public ResourceType Resource;
        public float Current;
    }

    [Serializable]
    internal sealed class SandboxSetup
    {
        [Tooltip("Optional unit prefab. Its stat profile, faction and starting tags are used unless set below")]
        public GameObject Unit;
        [Tooltip("Overrides the unit's stat profile")]
        public UnitStatProfile Profile;
        [Tooltip("Overrides the unit's faction")]
        public Faction Faction;
        [Tooltip("Added on top of the unit's starting tags")]
        public CombatTag[] Tags = Array.Empty<CombatTag>();
        [Tooltip("Base values that replace the profile's")]
        public StatValue[] Stats = Array.Empty<StatValue>();
        [Tooltip("Starting amounts, e.g. how much shield is left")]
        public ResourceValue[] Resources = Array.Empty<ResourceValue>();

        public UnitStatProfile EffectiveProfile => Profile != null ? Profile : UnitLibrary.ProfileOf(Unit);
        public Faction EffectiveFaction => Faction != null ? Faction : UnitLibrary.FactionOf(Unit);
    }

    [Serializable]
    internal sealed class TesterSettings
    {
        [Tooltip("Which steps to run: the pipeline's damage steps or its heal steps")]
        public TesterMode Mode;
        [Tooltip("Leave empty to use the defender's own pipeline")]
        public HealthPipeline Pipeline;
        [Min(0f)] public float Amount = 20f;
        public DamageType DamageType;
        public DamageFlags Flags;
        public HealFlags HealFlags;
        [Range(0f, 1f), Tooltip("Share of max health the target has before the heal")]
        public float StartHealth = 0.5f;
        [Tooltip("Optional definition passed as the cause, e.g. the ability that hit")]
        public GameDefinition Cause;
        [Tooltip("Hit a hitbox so Hitbox Multiplier steps have something to read")]
        public bool UseHitbox;
        [Min(0f)] public float HitboxMultiplier = 2f;
        public CombatTag HitZone;
        [Tooltip("The defender hits or heals itself")]
        public bool SelfHit;
        public RollMode Rolls = RollMode.Random;
        public int Seed = 1;
        [Range(10, 20000)] public int Samples = 1000;
        public SandboxSetup Attacker = new();
        public SandboxSetup Defender = new();

        public bool IsHeal => Mode == TesterMode.Heal;
        public HealthPipeline EffectivePipeline => Pipeline != null ? Pipeline : IsHeal ? UnitLibrary.HealPipelineOf(Defender.Unit) : UnitLibrary.PipelineOf(Defender.Unit);
    }
}
