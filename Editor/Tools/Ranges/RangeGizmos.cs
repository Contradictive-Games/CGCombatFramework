using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
#if UNITY_6000_3_OR_NEWER
using ObjectId = UnityEngine.EntityId;
#else
using ObjectId = System.Int32;
#endif

namespace CG.CombatFramework.Editor
{
    internal enum RangeScope { SelectedUnits, AllUnits }
    internal enum RangeAim { UnitAim, Mouse }

    internal static class RangeGizmos
    {
        public const string k_Title = "Range Gizmos";
        public const string k_On = "Ranges.On";
        public const string k_Scope = "Ranges.Scope";
        public const string k_Aim = "Ranges.Aim";
        public const string k_Labels = "Ranges.Labels";
        public const string k_Spread = "Ranges.Spread";
        public const string k_Paths = "Ranges.Paths";
        public const string k_Hits = "Ranges.Hits";
        public const string k_Fill = "Ranges.Fill";
        private const string k_Solo = "Ranges.Solo";
        private const string k_Hidden = "Ranges.Hidden.Units";
        private const string k_UnitSolo = "Ranges.Solo.Units";
        private const string k_Menu = StudioWindows.k_Menu + k_Title;
        private const int k_Depth = 12;
        private const float k_Step = 0.02f;
        private const float k_FillAlpha = 0.07f;

        private static readonly Color[] palette =
        {
            new(0.30f, 0.55f, 0.96f), new(0.91f, 0.57f, 0.23f), new(0.25f, 0.73f, 0.31f),
            new(0.86f, 0.38f, 0.64f), new(0.64f, 0.44f, 0.97f), new(0.22f, 0.77f, 0.81f)
        };
        private static readonly RaycastHit[] hits = new RaycastHit[32];
        private static GUIStyle label;
        private static AbilityDefinition solo;
        private static bool soloLoaded;
        private static HashSet<(string unit, string ability)> hidden;
        private static Dictionary<string, string> unitSolo;
        private static readonly Dictionary<ObjectId, string> keys = new();

        private struct Shot
        {
            public Vector3 Origin;
            public Vector3 Direction;
            public Vector3 AimPoint;
            public Unit Source;
            public Color Color;
        }

        public static event Action Changed;

        public static bool On => StudioPrefs.Get(k_On, false);
        public static bool Filtered => Solo != null || Hidden.Count > 0 || UnitSolos.Count > 0;

        public static AbilityDefinition Solo
        {
            get
            {
                if(soloLoaded) return solo;
                soloLoaded = true;
                string guid = StudioPrefs.GetString(k_Solo);
                solo = string.IsNullOrEmpty(guid) ? null : AssetDatabase.LoadAssetAtPath<AbilityDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                return solo;
            }
        }

        private static HashSet<(string unit, string ability)> Hidden
        {
            get
            {
                if(hidden != null) return hidden;
                hidden = new HashSet<(string unit, string ability)>();
                foreach(var pair in Split(StudioPrefs.GetString(k_Hidden)))
                {
                    hidden.Add(pair);
                }
                return hidden;
            }
        }

        private static Dictionary<string, string> UnitSolos
        {
            get
            {
                if(unitSolo != null) return unitSolo;
                unitSolo = new Dictionary<string, string>();
                foreach(var (unit, ability) in Split(StudioPrefs.GetString(k_UnitSolo)))
                {
                    unitSolo[unit] = ability;
                }
                return unitSolo;
            }
        }

        [InitializeOnLoadMethod]
        private static void Hook()
        {
            SceneView.duringSceneGui -= Draw;
            SceneView.duringSceneGui += Draw;
            StudioPrefs.Changed -= SceneView.RepaintAll;
            StudioPrefs.Changed += SceneView.RepaintAll;
            StudioWindows.RegisterWindow(k_Title, Toggle, () => On);
            StudioWindows.RegisterAssetAction("Solo Range in Scene", asset => asset is AbilityDefinition, asset => SoloOnly((AbilityDefinition)asset));
        }

        [MenuItem(k_Menu, false, 27)]
        private static void Toggle() => SetOn(!On);

        [MenuItem(k_Menu, true)]
        private static bool ValidateMenu()
        {
            Menu.SetChecked(k_Menu, On);
            return true;
        }

        public static bool IsShown(Unit unit, AbilityDefinition ability)
        {
            if(!On || unit == null || ability == null) return false;
            if(Solo != null) return Solo == ability;
            string key = KeyOf(unit);
            string guid = AssetChanges.GuidOf(ability);
            return UnitSolos.TryGetValue(key, out var only) ? only == guid : !Hidden.Contains((key, guid));
        }

        public static bool IsSolo(Unit unit, AbilityDefinition ability)
        {
            if(Solo != null || unit == null || ability == null) return false;
            return UnitSolos.TryGetValue(KeyOf(unit), out var only) && only == AssetChanges.GuidOf(ability);
        }

        public static bool Affects(Unit unit)
        {
            if(unit == null) return false;
            string key = KeyOf(unit);
            if(UnitSolos.ContainsKey(key)) return true;
            foreach(var (each, _) in Hidden)
            {
                if(each == key) return true;
            }
            return false;
        }

        public static string Summary()
        {
            if(Solo != null) return $"Solo: {StudioKinds.NameOf(Solo)}";
            int hiddenCount = 0;
            int soloCount = 0;
            foreach(var unit in Units())
            {
                if(unit == null) continue;
                string key = KeyOf(unit);
                if(UnitSolos.ContainsKey(key)) soloCount++;
                foreach(var (each, _) in Hidden)
                {
                    if(each == key) hiddenCount++;
                }
            }
            var parts = new List<string>();
            if(hiddenCount > 0) parts.Add($"{hiddenCount} hidden");
            if(soloCount > 0) parts.Add(soloCount == 1 ? "1 unit soloed" : $"{soloCount} units soloed");
            return parts.Count > 0 ? string.Join(" · ", parts) : "Every loadout ability";
        }

        public static void SetOn(bool on)
        {
            if(on == On) return;
            StudioPrefs.Store(k_On, on);
            Notify();
        }

        public static void SetSolo(AbilityDefinition ability)
        {
            if(ability == Solo) return;
            WriteSolo(ability);
            Notify();
        }

        public static void SoloOnly(AbilityDefinition ability)
        {
            WriteSolo(ability);
            StudioPrefs.Store(k_On, true);
            Notify();
        }

        public static void ToggleSolo(Unit unit, AbilityDefinition ability)
        {
            string guid = ability != null ? AssetChanges.GuidOf(ability) : null;
            if(unit == null || guid == null) return;
            string key = KeyOf(unit);
            if(On && IsSolo(unit, ability)) UnitSolos.Remove(key);
            else
            {
                UnitSolos[key] = guid;
                if(Solo != null) WriteSolo(null);
                StudioPrefs.Store(k_On, true);
            }
            WriteUnitSolos();
            Notify();
        }

        public static void Reveal(Unit unit, AbilityDefinition ability)
        {
            string guid = ability != null ? AssetChanges.GuidOf(ability) : null;
            if(unit == null || guid == null) return;
            string key = KeyOf(unit);
            if(Hidden.Remove((key, guid))) WriteHidden();
            if(UnitSolos.TryGetValue(key, out var only) && only != guid)
            {
                UnitSolos.Remove(key);
                WriteUnitSolos();
            }
            if(Solo != null && Solo != ability) WriteSolo(null);
            StudioPrefs.Store(k_On, true);
            Notify();
        }

        public static void Hide(Unit unit, AbilityDefinition ability)
        {
            string guid = ability != null ? AssetChanges.GuidOf(ability) : null;
            if(unit == null || guid == null) return;
            string key = KeyOf(unit);
            if(Solo == ability) WriteSolo(null);
            if(UnitSolos.TryGetValue(key, out var only) && only == guid)
            {
                UnitSolos.Remove(key);
                WriteUnitSolos();
            }
            if(Hidden.Add((key, guid))) WriteHidden();
            Notify();
        }

        public static void ShowAll(Unit unit)
        {
            if(unit == null) return;
            string key = KeyOf(unit);
            Hidden.RemoveWhere(pair => pair.unit == key);
            UnitSolos.Remove(key);
            WriteHidden();
            WriteUnitSolos();
            WriteSolo(null);
            Notify();
        }

        public static void ShowAll()
        {
            Hidden.Clear();
            UnitSolos.Clear();
            WriteHidden();
            WriteUnitSolos();
            WriteSolo(null);
            Notify();
        }

        public static void SetOption(string key, bool value)
        {
            StudioPrefs.Store(key, value);
            Notify();
        }

        public static void SetChoice(string key, int value)
        {
            StudioPrefs.Store(key, value);
            Notify();
        }

        private static string KeyOf(Unit unit)
        {
#if UNITY_6000_3_OR_NEWER
            var id = unit.GetEntityId();
#else
            int id = unit.GetInstanceID();
#endif
            if(keys.TryGetValue(id, out var key)) return key;
            var global = GlobalObjectId.GetGlobalObjectIdSlow(unit);
            key = global.identifierType != 0 ? "g" + global : "i" + id;
            if(keys.Count > 4096) keys.Clear();
            keys[id] = key;
            return key;
        }

        private static IEnumerable<(string unit, string ability)> Split(string text)
        {
            foreach(var item in text.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int split = item.IndexOf('>');
                if(split > 0) yield return (item.Substring(0, split), item.Substring(split + 1));
            }
        }

        private static string Join(IEnumerable<(string unit, string ability)> pairs)
        {
            var parts = new List<string>();
            foreach(var (unit, ability) in pairs)
            {
                if(unit.StartsWith("g")) parts.Add(unit + ">" + ability);
            }
            return string.Join("|", parts);
        }

        private static void WriteSolo(AbilityDefinition ability)
        {
            solo = ability;
            soloLoaded = true;
            StudioPrefs.Store(k_Solo, ability != null ? AssetChanges.GuidOf(ability) : string.Empty);
        }

        private static void WriteHidden() => StudioPrefs.Store(k_Hidden, Join(Hidden));

        private static void WriteUnitSolos()
        {
            var pairs = new List<(string unit, string ability)>();
            foreach(var pair in UnitSolos)
            {
                pairs.Add((pair.Key, pair.Value));
            }
            StudioPrefs.Store(k_UnitSolo, Join(pairs));
        }

        private static void Notify()
        {
            Changed?.Invoke();
            SceneView.RepaintAll();
        }

        private static void Draw(SceneView view)
        {
            if(!On) return;
            var evt = Event.current;
            bool mouse = (RangeAim)StudioPrefs.GetInt(k_Aim, 0) == RangeAim.Mouse;
            if(mouse && evt.type == EventType.MouseMove) view.Repaint();
            if(evt.type != EventType.Repaint) return;
            if(StudioPrefs.Get(k_Hits, true)) Physics.SyncTransforms();
            label ??= new GUIStyle(EditorStyles.miniBoldLabel);

            int index = 0;
            foreach(var unit in Units())
            {
                if(unit == null) continue;
                Aim(unit, mouse, out var origin, out var direction, out var aimPoint);
                foreach(var (ability, slot) in Abilities(unit))
                {
                    var shot = new Shot { Origin = origin, Direction = direction, AimPoint = aimPoint, Source = unit, Color = palette[index++ % palette.Length] };
                    string title = string.IsNullOrEmpty(slot) ? StudioKinds.NameOf(ability) : $"{slot}: {StudioKinds.NameOf(ability)}";
                    Text(origin + Vector3.up * 0.35f, title, shot.Color);
                    foreach(var delivery in ability.Deliveries ?? Array.Empty<IDelivery>())
                    {
                        Delivery(delivery, shot, 0);
                    }
                }
            }
        }

        private static IEnumerable<Unit> Units()
        {
            if((RangeScope)StudioPrefs.GetInt(k_Scope, 0) == RangeScope.AllUnits)
            {
                var stage = PrefabStageUtility.GetCurrentPrefabStage();
                if(stage != null) return stage.prefabContentsRoot.GetComponentsInChildren<Unit>();
#if UNITY_6000_5_OR_NEWER
                return Object.FindObjectsByType<Unit>();
#else
                return Object.FindObjectsByType<Unit>(FindObjectsSortMode.None);
#endif
            }
            var units = new List<Unit>();
            foreach(var selected in Selection.gameObjects)
            {
                var unit = selected.GetComponentInParent<Unit>();
                if(unit != null && !units.Contains(unit) && !EditorUtility.IsPersistent(unit)) units.Add(unit);
            }
            return units;
        }

        private static IEnumerable<(AbilityDefinition ability, string slot)> Abilities(Unit unit)
        {
            var only = Solo;
            string key = KeyOf(unit);
            UnitSolos.TryGetValue(key, out var unitOnly);
            bool found = false;
            foreach(var (ability, slot) in Loadout(unit))
            {
                if(only != null)
                {
                    if(ability != only) continue;
                }
                else
                {
                    string guid = AssetChanges.GuidOf(ability);
                    if(unitOnly != null ? guid != unitOnly : Hidden.Contains((key, guid))) continue;
                }
                found = true;
                yield return (ability, slot);
            }
            if(only != null && !found) yield return (only, "Not equipped");
        }

        private static IEnumerable<(AbilityDefinition ability, string slot)> Loadout(Unit unit)
        {
            var loadout = unit.GetComponent<AbilityLoadout>();
            if(loadout == null) yield break;
            if(Application.isPlaying && unit.IsSpawned && loadout.Equipped.Count > 0)
            {
                foreach(var pair in loadout.Equipped)
                {
                    if(pair.Value?.Definition != null) yield return (pair.Value.Definition, pair.Key != null ? StudioKinds.NameOf(pair.Key) : null);
                }
                yield break;
            }
            foreach(var entry in AbilityDamage.Read<AbilityLoadout.SlotEntry[]>(loadout, "startingLoadout") ?? Array.Empty<AbilityLoadout.SlotEntry>())
            {
                if(entry.Ability != null) yield return (entry.Ability, entry.Slot != null ? StudioKinds.NameOf(entry.Slot) : null);
            }
        }

        private static void Aim(Unit unit, bool mouse, out Vector3 origin, out Vector3 direction, out Vector3 aimPoint)
        {
            var tf = unit.transform;
            origin = tf.position;
            direction = tf.forward;
            aimPoint = origin + direction * 10f;
            bool flat = false;
            switch(unit.GetComponent<IAimProvider>())
            {
                case TransformAimProvider transformAim:
                    origin = transformAim.Origin;
                    aimPoint = transformAim.AimPoint;
                    direction = transformAim.Direction;
                    break;
                case GroundPlaneAimProvider ground:
                    origin = ground.Origin;
                    flat = true;
                    if(Application.isPlaying && ground.AimPoint != Vector3.zero)
                    {
                        aimPoint = ground.AimPoint;
                        direction = ground.Direction;
                    }
                    else
                    {
                        direction = Flatten(ground.Muzzle.forward, tf.forward);
                        aimPoint = origin + direction * 10f;
                    }
                    break;
                case IAimProvider other when Application.isPlaying:
                    origin = other.Origin;
                    aimPoint = other.AimPoint;
                    direction = other.Direction;
                    break;
            }

            if(!mouse) return;
            var ray = HandleUtility.GUIPointToWorldRay(Event.current.mousePosition);
            if(Blocking(unit, ray.origin, ray.direction, 5000f, out var hit, out _)) aimPoint = hit.point;
            else if(new Plane(Vector3.up, origin).Raycast(ray, out float enter)) aimPoint = ray.GetPoint(enter);
            else return;
            var to = aimPoint - origin;
            if(flat) to = Flatten(to, direction);
            if(to.sqrMagnitude > 0.0001f) direction = to.normalized;
        }

        private static void Delivery(object node, Shot shot, int depth)
        {
            if(node == null || depth > k_Depth) return;
            switch(node)
            {
                case HitDelivery delivery:
                    DrawTargeting(AbilityDamage.Read<ITargeting>(delivery, "targeting"), shot);
                    foreach(var action in AbilityDamage.Read<IAction[]>(delivery, "actions") ?? Array.Empty<IAction>())
                    {
                        Action(action, shot, depth + 1);
                    }
                    return;
                case ProjectileDelivery projectile:
                    Projectile(projectile, shot, depth);
                    return;
                case RadialDelivery radial:
                    Radial(radial, shot, depth);
                    return;
                case MoveOriginDelivery moved:
                    var point = Center(AbilityDamage.Read<OriginPoint>(moved, "from"), shot) + AbilityDamage.Read<Vector3>(moved, "offset");
                    var next = shot;
                    next.Origin = point;
                    next.Direction = Steer(AbilityDamage.Read<DeliveryDirection>(moved, "direction"), shot, point);
                    Dotted(shot.Origin, point, shot.Color);
                    Children(moved, next, depth);
                    return;
            }
            Children(node, shot, depth);
        }

        private static void Children(object node, Shot shot, int depth)
        {
            foreach(var (child, _) in AbilityDamage.Children(node))
            {
                if(child is IDelivery) Delivery(child, shot, depth + 1);
                else Action(child, shot, depth + 1);
            }
            if(!(node is WeightedRandomDelivery)) return;
            foreach(var option in AbilityDamage.Read<WeightedDelivery[]>(node, "options") ?? Array.Empty<WeightedDelivery>())
            {
                foreach(var delivery in option?.Deliveries ?? Array.Empty<IDelivery>())
                {
                    Delivery(delivery, shot, depth + 1);
                }
            }
        }

        private static void Action(object action, Shot shot, int depth)
        {
            if(action == null || depth > k_Depth) return;
            if(action is DeliverAction deliverAt)
            {
                var next = shot;
                if(AbilityDamage.Read<DeliverFrom>(deliverAt, "deliverFrom") != DeliverFrom.SourceAim)
                {
                    next.Origin = shot.AimPoint;
                    Dotted(shot.Origin, shot.AimPoint, shot.Color);
                }
                foreach(var delivery in AbilityDamage.Read<IDelivery[]>(deliverAt, "deliveries") ?? Array.Empty<IDelivery>())
                {
                    Delivery(delivery, next, depth + 1);
                }
                return;
            }
            Children(action, shot, depth);
        }

        private static void DrawTargeting(ITargeting targeting, Shot shot)
        {
            if(targeting == null) return;
            var color = shot.Color;
            switch(targeting)
            {
                case RaycastTargeting _:
                    Raycast(targeting, shot);
                    break;
                case SphereTargeting _:
                    var center = Center(AbilityDamage.Read<OriginPoint>(targeting, "center"), shot);
                    float radius = AbilityDamage.Read<float>(targeting, "radius");
                    Sphere(center, radius, color);
                    Text(center + Vector3.up * radius, $"Sphere {radius:0.##}m", color);
                    break;
                case ConeTargeting _:
                    float angle = AbilityDamage.Read<float>(targeting, "angle");
                    float range = AbilityDamage.Read<float>(targeting, "range");
                    var forward = AbilityDamage.Read<bool>(targeting, "flatten") ? Flatten(shot.Direction, shot.Source.transform.forward) : shot.Direction;
                    Cone(shot.Origin, forward, angle, range, color);
                    Text(shot.Origin + forward * range, $"Cone {angle:0}° · {range:0.##}m", color);
                    break;
                case BoxTargeting _:
                    Box(targeting, shot);
                    break;
                case ChainTargeting _:
                    float first = AbilityDamage.Read<float>(targeting, "firstRange");
                    float jump = AbilityDamage.Read<float>(targeting, "jumpRange");
                    int jumps = AbilityDamage.Read<int>(targeting, "jumps");
                    Disc(shot.Origin, first, color, true);
                    Disc(shot.AimPoint, jump, color, false);
                    Text(shot.Origin + Vector3.up * 0.2f + shot.Direction * first, $"Chain · first {first:0.##}m · {jumps} jumps of {jump:0.##}m", color);
                    break;
                case EveryoneTargeting _:
                    float distance = AbilityDamage.Read<float>(targeting, "maxDistance");
                    if(distance > 0f) Disc(shot.Origin, distance, color, false);
                    Text(shot.Origin + Vector3.up * 0.6f, distance > 0f ? $"Everyone within {distance:0.##}m" : "Everyone on the map", color);
                    break;
                default:
                    Text(shot.Origin + Vector3.up * 0.6f, BlockTypes.DisplayName(targeting.GetType()), color);
                    break;
            }
        }

        private static void Raycast(ITargeting targeting, Shot shot)
        {
            var color = shot.Color;
            float range = AbilityDamage.Read<float>(targeting, "range");
            float radius = AbilityDamage.Read<float>(targeting, "radius");
            float spread = AbilityDamage.Read<float>(targeting, "spreadDegrees");
            bool sideways = AbilityDamage.Read<bool>(targeting, "horizontalSpreadOnly");
            var dir = shot.Direction.sqrMagnitude > 0.0001f ? shot.Direction.normalized : Vector3.forward;
            var end = shot.Origin + dir * range;

            float reach = range;
            if(StudioPrefs.Get(k_Hits, true) && Blocking(shot.Source, shot.Origin, dir, range, out var hit, out var hitUnit))
            {
                reach = hit.distance;
                Marker(hit.point, color);
                Text(hit.point + Vector3.up * 0.25f, hitUnit != null ? $"hits {hitUnit.DisplayName} at {hit.distance:0.#}m" : $"blocked at {hit.distance:0.#}m", color);
            }
            Line(shot.Origin, shot.Origin + dir * reach, color, 2f);
            if(reach < range) Dotted(shot.Origin + dir * reach, end, color);

            if(radius > 0f)
            {
                using(new Handles.DrawingScope(color))
                {
                    Handles.DrawWireDisc(shot.Origin, dir, radius);
                    Handles.DrawWireDisc(end, dir, radius);
                    var side = Vector3.Cross(dir, Vector3.up).sqrMagnitude > 0.0001f ? Vector3.Cross(dir, Vector3.up).normalized : Vector3.right;
                    var up = Vector3.Cross(side, dir).normalized;
                    foreach(var offset in new[] { side, -side, up, -up })
                    {
                        Handles.DrawLine(shot.Origin + offset * radius, end + offset * radius);
                    }
                }
            }

            if(spread > 0f && StudioPrefs.Get(k_Spread, true))
            {
                var rotation = Quaternion.LookRotation(dir);
                var left = rotation * Quaternion.Euler(0f, -spread, 0f) * Vector3.forward;
                Faint(shot.Origin, shot.Origin + left * range, color);
                Faint(shot.Origin, shot.Origin + rotation * Quaternion.Euler(0f, spread, 0f) * Vector3.forward * range, color);
                if(!sideways)
                {
                    Faint(shot.Origin, shot.Origin + rotation * Quaternion.Euler(-spread, 0f, 0f) * Vector3.forward * range, color);
                    Faint(shot.Origin, shot.Origin + rotation * Quaternion.Euler(spread, 0f, 0f) * Vector3.forward * range, color);
                }
                using(new Handles.DrawingScope(Faded(color, 0.5f)))
                {
                    Handles.DrawWireArc(shot.Origin, rotation * Vector3.up, left, spread * 2f, range);
                }
            }
            string text = $"Raycast {range:0.##}m";
            if(radius > 0f) text += $" · {radius:0.##}m wide";
            if(spread > 0f) text += $" · ±{spread:0.#}°";
            Text(end, text, color);
        }

        private static void Box(ITargeting targeting, Shot shot)
        {
            float length = AbilityDamage.Read<float>(targeting, "length");
            float width = AbilityDamage.Read<float>(targeting, "width");
            float height = AbilityDamage.Read<float>(targeting, "height");
            var forward = AbilityDamage.Read<bool>(targeting, "flatten") ? Flatten(shot.Direction, shot.Source.transform.forward) : shot.Direction.normalized;
            var center = shot.Origin + forward * (length * 0.5f);
            using(new Handles.DrawingScope(shot.Color, Matrix4x4.TRS(center, Quaternion.LookRotation(forward), Vector3.one)))
            {
                Handles.DrawWireCube(Vector3.zero, new Vector3(width, height, length));
            }
            Text(shot.Origin + forward * length, $"Box {length:0.##} × {width:0.##} × {height:0.##}m", shot.Color);
        }

        private static void Radial(RadialDelivery radial, Shot shot, int depth)
        {
            int count = Mathf.Max(1, AbilityDamage.Read<int>(radial, "count"));
            float arc = AbilityDamage.Read<float>(radial, "arc");
            float offset = AbilityDamage.Read<float>(radial, "offset");
            bool ring = arc >= 359.9f;
            float reach = Vector3.Distance(shot.Origin, shot.AimPoint);
            for(int i = 0; i < count; i++)
            {
                float t = ring ? (float)i / count : count == 1 ? 0.5f : (float)i / (count - 1);
                float angle = offset + (ring ? t * 360f : (t - 0.5f) * arc);
                var next = shot;
                next.Direction = Quaternion.AngleAxis(angle, Vector3.up) * shot.Direction;
                next.AimPoint = shot.Origin + next.Direction * reach;
                foreach(var delivery in AbilityDamage.Read<IDelivery[]>(radial, "deliveries") ?? Array.Empty<IDelivery>())
                {
                    Delivery(delivery, next, depth + 1);
                }
            }
        }

        private static void Projectile(ProjectileDelivery projectile, Shot shot, int depth)
        {
            var color = shot.Color;
            float speed = AbilityDamage.Read<float>(projectile, "speed");
            float lifetime = AbilityDamage.Read<float>(projectile, "lifetime");
            float gravity = AbilityDamage.Read<float>(projectile, "gravity");
            float radius = AbilityDamage.Read<float>(projectile, "radius");
            float spread = AbilityDamage.Read<float>(projectile, "spreadDegrees");
            float homing = AbilityDamage.Read<float>(projectile, "homingTurnRate");
            bool arc = AbilityDamage.Read<bool>(projectile, "arcToAimPoint");

            var velocity = arc && gravity > 0f ? ArcVelocity(shot.Origin, shot.AimPoint, shot.Direction, speed, gravity) : shot.Direction.normalized * speed;
            var points = new List<Vector3> { shot.Origin };
            var position = shot.Origin;
            Unit hitUnit = null;
            bool hitSomething = false;
            float travelled = 0f;
            bool paths = StudioPrefs.Get(k_Paths, true);
            bool test = StudioPrefs.Get(k_Hits, true);
            for(float time = 0f; time < lifetime; time += k_Step)
            {
                if(gravity > 0f) velocity += Vector3.down * (gravity * k_Step);
                var move = velocity * k_Step;
                float length = move.magnitude;
                if(test && length > 0.0001f && Blocking(shot.Source, position, move / length, length + radius, out var hit, out hitUnit))
                {
                    position += move / length * hit.distance;
                    points.Add(position);
                    hitSomething = true;
                    break;
                }
                position += move;
                travelled += length;
                points.Add(position);
            }

            if(paths)
            {
                using(new Handles.DrawingScope(color))
                {
                    Handles.DrawAAPolyLine(2f, points.ToArray());
                }
            }
            else Dotted(shot.Origin, position, color);
            Marker(position, color);
            if(radius > 0f) Sphere(position, radius, Faded(color, 0.7f));
            if(spread > 0f && StudioPrefs.Get(k_Spread, true))
            {
                var rotation = Quaternion.LookRotation(shot.Direction.sqrMagnitude > 0.0001f ? shot.Direction : Vector3.forward);
                float preview = Mathf.Min(4f, speed * lifetime);
                Faint(shot.Origin, shot.Origin + rotation * Quaternion.Euler(0f, -spread, 0f) * Vector3.forward * preview, color);
                Faint(shot.Origin, shot.Origin + rotation * Quaternion.Euler(0f, spread, 0f) * Vector3.forward * preview, color);
            }
            if(homing > 0f) Disc(position, AbilityDamage.Read<float>(projectile, "homingRadius"), color, true);

            string text = $"Projectile {speed:0.#}m/s · {lifetime:0.##}s";
            if(hitSomething) text += hitUnit != null ? $" · hits {hitUnit.DisplayName}" : " · hits the world";
            else text += $" · {travelled:0.#}m";
            if(homing > 0f) text += " · homing";
            Text(position + Vector3.up * 0.3f, text, color);

            var landed = shot;
            landed.Origin = position;
            landed.AimPoint = position;
            if(velocity.sqrMagnitude > 0.0001f) landed.Direction = velocity.normalized;
            foreach(var delivery in AbilityDamage.Read<IDelivery[]>(projectile, "onStop") ?? Array.Empty<IDelivery>())
            {
                Delivery(delivery, landed, depth + 1);
            }
            foreach(var delivery in AbilityDamage.Read<IDelivery[]>(projectile, "onHitUnit") ?? Array.Empty<IDelivery>())
            {
                Delivery(delivery, landed, depth + 1);
            }
        }

        private static Vector3 ArcVelocity(Vector3 from, Vector3 to, Vector3 fallback, float speed, float gravity)
        {
            var flat = to - from;
            float height = flat.y;
            flat.y = 0f;
            float distance = flat.magnitude;
            if(distance < 0.01f || speed <= 0f) return fallback.normalized * speed;
            float time = distance / speed;
            float vertical = height / time + 0.5f * gravity * time;
            return flat / distance * speed + Vector3.up * vertical;
        }

        private static bool Blocking(Unit self, Vector3 origin, Vector3 direction, float distance, out RaycastHit first, out Unit unit)
        {
            first = default;
            unit = null;
            var scene = self != null ? self.gameObject.scene.GetPhysicsScene() : Physics.defaultPhysicsScene;
            int count = scene.Raycast(origin, direction, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            bool found = false;
            for(int i = 0; i < count; i++)
            {
                var owner = hits[i].collider.GetComponentInParent<Unit>();
                if(self != null && owner == self) continue;
                if(hits[i].distance >= best) continue;
                best = hits[i].distance;
                first = hits[i];
                unit = owner;
                found = true;
            }
            return found;
        }

        private static Vector3 Center(OriginPoint center, Shot shot)
        {
            switch(center)
            {
                case OriginPoint.Source: return shot.Source != null ? shot.Source.transform.position : shot.Origin;
                case OriginPoint.AimPoint:
                case OriginPoint.Target: return shot.AimPoint;
                default: return shot.Origin;
            }
        }

        private static Vector3 Steer(DeliveryDirection steer, Shot shot, Vector3 point)
        {
            switch(steer)
            {
                case DeliveryDirection.Down: return Vector3.down;
                case DeliveryDirection.TowardAimPoint:
                case DeliveryDirection.TowardTarget:
                    var toward = shot.AimPoint - point;
                    return toward.sqrMagnitude > 0.0001f ? toward.normalized : shot.Direction;
                default: return shot.Direction;
            }
        }

        private static Vector3 Flatten(Vector3 vector, Vector3 fallback)
        {
            vector.y = 0f;
            if(vector.sqrMagnitude > 0.0001f) return vector.normalized;
            fallback.y = 0f;
            return fallback.sqrMagnitude > 0.0001f ? fallback.normalized : Vector3.forward;
        }

        private static void Cone(Vector3 origin, Vector3 forward, float angle, float range, Color color)
        {
            var from = Quaternion.AngleAxis(-angle * 0.5f, Vector3.up) * forward;
            if(StudioPrefs.Get(k_Fill, true))
            {
                using(new Handles.DrawingScope(Faded(color, k_FillAlpha)))
                {
                    Handles.DrawSolidArc(origin, Vector3.up, from, angle, range);
                }
            }
            using(new Handles.DrawingScope(color))
            {
                Handles.DrawWireArc(origin, Vector3.up, from, angle, range, 2f);
                if(angle < 360f)
                {
                    Handles.DrawLine(origin, origin + from * range, 2f);
                    Handles.DrawLine(origin, origin + Quaternion.AngleAxis(angle, Vector3.up) * from * range, 2f);
                }
            }
        }

        private static void Sphere(Vector3 center, float radius, Color color)
        {
            if(StudioPrefs.Get(k_Fill, true))
            {
                using(new Handles.DrawingScope(Faded(color, k_FillAlpha)))
                {
                    Handles.DrawSolidDisc(center, Vector3.up, radius);
                }
            }
            using(new Handles.DrawingScope(color))
            {
                Handles.DrawWireDisc(center, Vector3.up, radius, 2f);
                Handles.DrawWireDisc(center, Vector3.right, radius);
                Handles.DrawWireDisc(center, Vector3.forward, radius);
            }
        }

        private static void Disc(Vector3 center, float radius, Color color, bool dotted)
        {
            if(radius <= 0f) return;
            using(new Handles.DrawingScope(dotted ? Faded(color, 0.5f) : color))
            {
                Handles.DrawWireDisc(center, Vector3.up, radius, dotted ? 1f : 2f);
            }
        }

        private static void Marker(Vector3 point, Color color)
        {
            using(new Handles.DrawingScope(color))
            {
                float size = HandleUtility.GetHandleSize(point) * 0.08f;
                Handles.DrawSolidDisc(point, Camera.current != null ? -Camera.current.transform.forward : Vector3.up, size);
            }
        }

        private static void Line(Vector3 from, Vector3 to, Color color, float thickness)
        {
            using(new Handles.DrawingScope(color))
            {
                Handles.DrawLine(from, to, thickness);
            }
        }

        private static void Faint(Vector3 from, Vector3 to, Color color)
        {
            using(new Handles.DrawingScope(Faded(color, 0.45f)))
            {
                Handles.DrawLine(from, to);
            }
        }

        private static void Dotted(Vector3 from, Vector3 to, Color color)
        {
            using(new Handles.DrawingScope(Faded(color, 0.6f)))
            {
                Handles.DrawDottedLine(from, to, 4f);
            }
        }

        private static void Text(Vector3 position, string text, Color color)
        {
            if(!StudioPrefs.Get(k_Labels, true)) return;
            label.normal.textColor = color;
            Handles.Label(position, text, label);
        }

        private static Color Faded(Color color, float alpha) => new(color.r, color.g, color.b, alpha);
    }
}
