using Unity.Profiling;

namespace CG.CombatFramework
{
    public static class CombatProfiler
    {
        public const string TickName = "CG.Combat.Tick";
        public const string AbilitiesName = "CG.Combat.Abilities";
        public const string HitDeliveryName = "CG.Combat.HitDelivery";
        public const string DamageName = "CG.Combat.Damage";
        public const string StatusEffectsName = "CG.Combat.StatusEffects";
        public const string ProjectilesName = "CG.Combat.Projectiles";

        public static readonly ProfilerMarker Tick = new(TickName);
        public static readonly ProfilerMarker Abilities = new(AbilitiesName);
        public static readonly ProfilerMarker HitDelivery = new(HitDeliveryName);
        public static readonly ProfilerMarker Damage = new(DamageName);
        public static readonly ProfilerMarker StatusEffects = new(StatusEffectsName);
        public static readonly ProfilerMarker Projectiles = new(ProjectilesName);
    }
}