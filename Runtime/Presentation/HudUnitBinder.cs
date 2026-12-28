using System.Collections.Generic;
using UnityEngine;

namespace CG.CombatFramework
{
    /// <summary>
    /// This is useful for HUD element thats live in scene like Player's HUD, or boss's health bar
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu(Globals.k_PACKAGE_NAME + "/Presentation/Hud Unit Binder")]
    public sealed class HudUnitBinder: MonoBehaviour
    {
        [SerializeField, Tooltip("The first spawned unit with this tag drives every IUnitView under this object")]
        private CombatTag unitTag;

        private readonly List<IUnitView> views = new();
        private UnitWatcher watcher;

        public IUnit Bound { get; private set; }

        private void Awake() => GetComponentsInChildren(true, views);

        private void OnEnable()
        {
            if(unitTag == null)
            {
                Debug.LogError("[HudUnitBinder] No unit tag set, nothing will be bound", this);
                return;
            }
            watcher = new UnitWatcher(unit => unit.Tags.Has(unitTag), Bind, Unbind);
        }


        private void OnDisable()
        {
            watcher?.Dispose();
            watcher = null;
            Unbind(Bound);
        }

        private void Bind(IUnit unit)
        {
            if(Bound != null) return;
            Bound = unit;
            for(int i = 0; i < views.Count; i++)
            {
                views[i].Bind(unit);
            }
        }

        private void Unbind(IUnit unit)
        {
            if(unit == null || !ReferenceEquals(unit, Bound)) return;
            for(int i = 0 ; i < views.Count; i++)
            {
                views[i].Unbind();
            }
            Bound = null;
            if(watcher != null && watcher.Tracked.Count > 0) Bind(watcher.Tracked[0]);
        }
    }
}
