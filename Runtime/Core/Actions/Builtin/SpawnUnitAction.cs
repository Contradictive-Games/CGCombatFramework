using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Units/Spawn Unit")]
    [BlockInfo("Spawns a unit prefab at the target (or the hit point), optionally owned by the source and using its faction.", Example = "Drop a turret where the grenade lands"), MovedFrom(false, sourceClassName: "SpawnUnitPayload")]
    public sealed class SpawnUnitAction : IAction
    {
        [SerializeField, Tooltip("What will be spawned")] private Unit prefab;
        [SerializeField] private bool ownedBySource = true;
        [SerializeField] private bool useSourceFaction = true;
        [SerializeField, Tooltip("Replaces the prefab's arrival tags when set")]
        private CombatTag[] arrivalTags = System.Array.Empty<CombatTag>();

        public void Apply(in ActionContext ctx)
        {
            if(prefab == null) return;
            var source = ctx.SourceUnit;
            var target = ctx.TargetUnit;
            Vector3 at = target != null ? target.Transform.position : ctx.Hit.Point;
            Quaternion rot = source != null ? source.Transform.rotation : Quaternion.identity;
            var faction = useSourceFaction && source != null ? source.Faction : null;

            CombatServices.Spawner.Spawn(prefab, new SpawnData(at, rot, default, ownedBySource ? source : null, faction, arrivalTags: arrivalTags));
        }
    }
}
