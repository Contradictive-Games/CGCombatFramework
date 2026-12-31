# CG Combat Framework Changelog

## [Unreleased]

### Added
- On Hit and On Avoided actions on Deal Damage
- Hit Chance damage step, which fails as Missed
- Bypass Tag on the Evade step
- When and Types on the On Damage Dealt trigger, Types and Crits Only on On Damage Taken
- Heals go through their own list of steps on the Health Pipeline, with an optional Heal Pipeline override on the Health Component
- `IPipelineStep`, for one step that works on both damage and heals. Critical Strike, Immune With Tag, Flat Reduction and the new Stat Multiplier use it
- Heal Absorb status effect behavior and heal step, `unit.GetHealAbsorb()` and `HealAbsorbChangedEvent` to show it on a health bar
- Cannot Block damage flag, which goes through Immune With Tag and damage type immunity
- Ignore Periodic on Critical Strike, off by default
- Flags on the Heal action (Cannot Crit, Periodic, Cannot Block and No Absorb)
- Absorbed and Result on `HealResult`
- `IStatusEffectBehavior.OnReapplied`, called when an active effect is applied again
- Pipeline Tester can test heals, Effect Timeline can heal the host, and Combat Doctor finds pipelines without a Heal Absorb step
- Heal Absorb effect template
- `IHealth.ApplyHeal(in HealRequest)`. Custom `IHealth` types keep working without it
- Damage Modifier status effect behavior and Status Modifiers damage step, for marks, buffs, and auras that change damage dealt/taken
- Mark effect template, and Combat Doctor finds pipelines without a Status Modifiers step
- Empower Next Attack status effect behavior, which makes the next attack hit harder, crit, ignore defenses or run extra actions. A whole burst or channel uses one stack
- Empowered Attack effect template
- `ActionContext.Empower`, for custom damage steps and actions
- Blocked By tags on abilities and on the Ability Loadout. While the unit has one, the abilities can't fire (`FireBlockReason.Blocked`), and a charge, channel or burst in progress is interrupted
- `Ability.Interrupt()`, `Ability.IsBlocked` and an optional `IFireModeState.Interrupt`. Custom fire modes without it are cancelled
- Death Save status effect behavior and damage step, for cheat death effects. A hit that would kill sets health to a share of max instead and runs actions
- Cheat Death effect template, and Combat Doctor finds pipelines without a Death Save step
- Pick and Pool on the Reduce Cooldown action, to shorten or finish one random cooldown
- `unit.Find<T>()`, which does the same as `unit.TryGet<T>()` but is faster in IL2CPP builds. Use it in custom blocks that run often
- `IStatusEffects.RemoveStacks`. Custom `IStatusEffects` types keep working, but remove the whole effect until they implement it

### Changed
- Faster damage, combat ticks, delayed actions, status effects, stat, resource and tag lookups, hit sorting and projectiles, without extra allocations
- `Target` and `Hit` on `ActionContext` are no longer read-only. Blocks still can't change the context they are given
- An ability stopped by its own shot raises one `FiringPhaseChangedEvent` instead of two
- The Standard pipeline template ends with a Death Save step
- **Breaking** `DamagePipeline` is now `HealthPipeline`, with `DamageSteps` (was `Steps`) and `HealSteps`. Saved assets upgrade by themselves
- `HealReceivedEvent` and `HealDealtEvent` are also raised with 0 healed when a heal is blocked or fully absorbed. On Healed only reacts to heals that restored health
- `DamageCalculation` keeps its values in a shared `HealthCalculation`. Steps that use `calc.Amount` and the other properties work as before
- **Breaking** Renamed core concepts. Saved assets, prefabs and scenes upgrade by themselves, code that uses the old names has to be updated

| Old | New |
|---|---|
| `Firable`, `FirableDefinition`, `FirableSlot`, `FirableLoadout` | `Ability`, `AbilityDefinition`, `AbilitySlot`, `AbilityLoadout` |
| `IPayload`, `Payloads`, `...Payload` blocks | `IAction`, `Actions`, `...Action` blocks |
| `PayloadsBehavior`, `PayloadEvent` | `ActionsBehavior`, `ActionEvent` |
| `EffectContext`, `DeliveryContext.Effect` | `ActionContext`, `DeliveryContext.Action` |
| `IEmission.Emit`, `...Emission` blocks | `IDelivery.Deliver`, `...Delivery` blocks |
| `Delivery` | `HitDelivery` (menu name Hit) |
| `EmitFromEmission`, `PayloadsEmission` | `MoveOriginDelivery`, `AtPointDelivery` |
| `EmitAtPayload`, `EmitFrom`, `EmitDirection` | `DeliverAction`, `DeliverFrom`, `DeliveryDirection` |
| `IHitQuery.Query`, `...Query` blocks | `ITargeting.FindTargets`, `...Targeting` blocks |
| `QueryCenter`, `FallOffFrom.QueryOrigin` | `OriginPoint`, `FallOffFrom.TargetingOrigin` |
| `EmitWithoutGates` | `DeliverWithoutGates` |
| Firable Lab | Ability Lab |

- **Breaking** Definition IDs use `ability.` and `ability_slot.` instead of `firable.` and `firable_slot.`, so anything that saved an old ID no longer matches
- **Breaking** Assets still holding the long-removed `DirectTargetQuery` no longer upgrade
- On Damage Taken's Avoided option only counts evaded and missed hits, no longer immune or blocked ones. Either also skips those, and landed hits now have to reach Minimum Damage


## [v0.3.3] - 2026-12-28

### Added
- Can Hit filter on Raycast queries and Projectile emissions, to let shots pass through allies
- `CombatScheduler.Cancel` and `CancelFrom`, and Cancel If Source Dies on Delayed emissions and Delay payloads
- Line Of Sight condition
- `OnFired`, `OnReloaded`, `OnHealed`, `OnResourceDepleted`, `OnEffectApplied`, `OnEffectRemoved` and `OnTagAdded` triggers
- Equipped Modifiers on firables, active while the firable is in a loadout slot
- Hud Unit Binder, to drive a screen HUD from the first unit with a tag
- `IStat.TrySetModifierValue` and `FirableLoadout.Firables`

### Changed
- Projectiles with Stop After Last Unit off now stop at walls after their last unit
- Stat modifiers from status effects use the effect instance as their source
- Faster projectiles, area hits on crowds, stat recalculation, resource regen and faction checks

### Fixed
- Projectiles with radius 0 passing through units that moved onto them
- An exception in one tickable or unit component stopping the others from ticking
- Health changing wrongly when a max health effect gained or lost a stack
- Area queries using a random collider of units with several colliders
- Charge and Full Auto staying active after the owner died
- Missing killing blow and `FinalBlow` when a health changed handler dealt damage
- Garbage from Add Ammo, Reduce Cooldown and status effect stack changes
- `DEVELOPMENT_BUILD` deprecation warning in Unity 6000.7

## [v0.3.2] - 2026-12-15

### Fixed
- Compile errors in Unity 6000.7, where `GetInstanceID` and `InstanceIDToObject` are no longer usable. Unity 6000.0 and up is still supported
- Static field cleanup warnings (`UAL0010` and `UAL0013`) from the package in Unity 6000.7

## [v0.3.1] - 2026-11-05

### Added
- `Color` and `Icon` on `[BlockInfo]`, and a `[BlockInfo]` constructor without a description
- Block icons from SVG path data (`path:` filled, `stroke:` outlined), built-in glyph names, `VectorImage`, sprite or texture asset paths, or Unity editor icon names
- Data color and icon for `IDefinitionData` blocks
- Custom unit parts in the Combat Studio, Unit inspector and unit wizard: every `IUnitComponent`, `[UnitPart]` behaviour and arrival or departure sequence, with needs from `[RequireComponent]`
- `[UnitPart]` attribute with `Label`, `Description`, `Group`, `Color`, `Icon`, `Order` and `Hidden`
- Despawn On Death part, on the Enemy, Destructible and Summon presets
- Unit check for unit components on child objects
- Combat Studio unit cards for the fields of every part without its own card, custom parts included
- Parts menu in the Unit inspector and Combat Studio unit headers to go to or add parts, and to remove them in the Studio
- Double click a part chip in the Unit inspector, or a part card in the Combat Studio, to jump to it
- Enhanced inspector descriptions for custom unit parts, Despawn On Death, Rigidbody Knockback and the aim providers
- Right click a Combat Studio unit card to remove its part, collapse or expand every card, or use the Parts menu
- The Combat Studio remembers which unit cards are collapsed, for each unit
- `[DefinitionInfo]` attribute with `Title`, `Group`, `Description`, `Color`, `Icon` and `Order` for `GameDefinition` types, used by the Database, Combat Doctor and Usage Finder
- Database category sections: Combat, one per `[DefinitionInfo]` `Group` (nest with `/`) and Other, with a Group Categories toggle
- Database column toggles in View › Columns
- Descriptions for the built-in Database categories
- Combat Studio and Database detail headers show the asset's `Description`, and their type chip shows the type's description as a tooltip
- `BlockTypePicker.Show` overload that takes the slot's current type and highlights it

### Changed
- **Breaking** Removed `CombatInspector.Description(Type)`. `Style` and `About` now default to the inspected unit part's style and description
- Built-in unit parts and Database types use `[UnitPart]` and `[DefinitionInfo]`
- Block type pickers are one list with collapsible folder headings, each block's own icon, a description pane, and search by name or folder
- Adding a unit part also adds the parts it needs, and removing one also removes the parts that need it
- Improve Combat Studio and Database performance in large projects: unit scans are cached and only recheck changed prefabs, and saving assets unrelated to combat no longer refreshes them
- Unit previews in the Database load in place instead of rebuilding the grid
- Combat Studio and Database searches wait until typing pauses
- Database Category Counts and Empty Categories moved to a View button on the Categories pane
- Usage Finder groups unused definitions by Database category
- Tag Tree drop strip sits below the tree, and dropping on the empty space under the last tag also makes it top level

### Fixed
- Stat and loadout entries showed "No GUI Implemented" in IMGUI inspectors
- Block type pickers sometimes opened with red, unstyled items and an "Unable to find style" warning
- The Combat Studio unit overview jumped and re-expanded collapsed cards after adding or removing a part
- Unit previews in the Combat Studio list could stay blank after the unit changed
- Combat Studio outline hid rows after turning Compact Rows on or off
- Database duplicate ID badges stayed after the duplicate was fixed
- Unit inspector warnings stayed after fixing the unit's other components, its profile or its definitions
- Combat Studio problem badges could lag behind edits

## [v0.3.0] - 2026-11-01

### Added
- Editor windows in `Tools/CG Combat Framework`:
    - Combat Studio: edit units, firables, status effects and damage pipelines, search and drag to reorder
    - Pipeline Tester: trace hits through each step of a damage pipeline
    - Database: browse every definition, pipeline and unit prefab by category
    - Combat Doctor: find setup problems across all combat assets and units, with fixes
    - Usage Finder: see where an asset or block type is used, and find unused definitions
    - Firable Lab: simulate a firable's DPS, time to kill and reach, or compare every firable
    - Effect Timeline: play a status effect out tick by tick on a sandbox unit
    - Combat Monitor: watch live units and the combat log (including regen, every built-in event and your own events, with a toggle per category) in play mode, and run debug actions on one or more units
    - Faction Matrix: edit every faction relation in one grid
    - Tag Tree: view and re-parent the tag hierarchy
    - Range Gizmos: draw gizmos for ranges and projectile paths in the Scene view, with per-unit Hide and Solo
- Enhanced inspectors for Unit and its components (turn off in `Tools/CG Combat Framework/Enhanced Inspectors`)
- `[SelectType]` fields draw with category colors, a searchable type picker, one-line summaries and a copy/paste menu
- `[BlockInfo]` attribute to describe a building block (every built-in block has one), and `BlockSummary.Register` for custom summaries
- Compact `ScalableValue` drawer and inline rows for stat and loadout entries
- Type colors for damage types, resource types and factions in block summaries
- `Assets/CG Combat Framework/Find Usages` in the Project window's right click menu
- Regen While Dead on resource entries, Delay From Break Only on Shield Absorb, and `IResource.RestartLossTimer()`
- Add built-in events:
    - Lifecycle: `UnitArriving`, `UnitArrived`, `DespawnScheduled`, `UnitDeparting`, `UnitReleased`
    - Firing: `FiringPhaseChanged` (with a `FiringEndReason` for every built-in fire mode), `FirableCharged`, `FirableEquipped`, `FirableUnequipped`, `CooldownStarted`, `CooldownEnded`, `ChargesChanged`, `AmmoChanged`
    - Resources and stats: `ResourceChanged` (every change, including regen and max changes), `ResourceDepleted`, `ResourceFilled`, `ResourceRegenStarted`, `ResourceRegenStopped`, `StatChanged`
    - Status effects: `StatusEffectStacksChanged`, `StatusEffectTicked`, `StatusEffectTriggered`
    - Health and movement: `Revived`, `Knockback`, `Teleported`
    - Projectiles: `ProjectileLaunched`, `ProjectileBounced`, `ProjectileStopped` (with a `ProjectileStopReason`)
    - Scheduling: `Scheduled`, `ScheduleResolved`, `ScheduleCancelled`. `CombatScheduler.Schedule` returns the key they share
    - Global only: `PauseChanged`, `SessionEnded`
- `IHealthListener`, `IResourceListener` and `IStatListener` for reactions that must run in a fixed order, registered with `AddListener` / `RemoveListener` on `IHealth`, `IReadonlyResource` and `IReadonlyStat`, plus `ListenerList<T>` to keep them in your own implementations
- `EventBus.SubscriberCount`
- Unit logs a warning when it despawns with more handlers on its bus than at its last despawn in editor and dev builds
- `IArrivalSequence` and `IDepartureSequence` for timed spawn and despawn presentation, with Arrival Tags and Arrive On Start on `Unit`
- Despawn On Death component
- `IUnitComponent.OnReleased`, `IUnit.IsArriving` / `IsDeparting` and `IHealth.LastDeath`
- Ignore Dead on Sphere, Box, Cone, Unit and Chain queries
- `CombatServices.Time`, seconds of combat time that pause with combat. `CombatScheduler` runs on it
- Data list on `GameDefinition` for your own `IDefinitionData`, read with `IGameDefinition.Data` / `TryGetData<T>()`

### Changed
- **Breaking** Drop `EffectContext` from `ResourceChange`, add `IUnit Source`
- **Breaking** Removed every public C# event: `IUnit.OnSpawned` / `OnDespawned`, `Firable.OnFired` / `OnBlocked`, `FirableLoadout.OnEquipped` / `OnUnequipped`, `IHealth.OnDamaged` / `OnHealed` / `OnDied` / `OnRevived`, `IReadonlyResource.OnChanged` / `OnDepleted`, `IReadonlyStat.OnChanged`, `StatusEffectsComponent.OnApplied` / `OnRemoved` and `CombatServices.OnPauseChanged`. Subscribe to  matching bus event, or use listener interface when order matters
- **Breaking** Custom `IHealth` must now implement `AddListener` / `RemoveListener` and call their listeners after raising `DiedEvent` and `RevivedEvent`
- `CombatTicker` no longer looks up pending removals for every tickable when nothing is pending, and `ResourceComponent` ticks its resources from a flat array
- Improve Event Bus performance
- Improve `TagContainer` performance
- Improve `Unit.TryGet` performance
- Improve `StatBlock`, `ResourceComponent` and `FirableLoadout` lookup performance
- `CombatTag.Parent` is now a property, serialized as `parent`
- **Breaking** Events now must implement `ICombatEvent`
- **Breaking** Event fields follow one convention: `Unit` (the unit whose bus it's raised on) first, then `Source` (who caused it) or `Target` (who it was done to)
    - Damage and heal events: `SourceUnit` / `TargetUnit` → `Unit` + `Source` (received) or `Unit` + `Target` (dealt)
    - `FiredEvent`, `FireBlockedEvent`: `Owner` → `Unit`. Status effect events: `Host` / `Owner` → `Unit`
    - `DiedEvent` gains `Unit` and `Killer`, `KilledUnitEvent` gains `Unit` and `Victim`
    - Reload events hold the runtime `Firable` instead of its `FirableDefinition`
- **Breaking** Removed `ChannelEvent` and `ChannelEndReason`. Use `FiringPhaseChangedEvent` and `FiringEndReason`
- `IHealth.Revive` takes an optional `EffectContext`, so `RevivedEvent` knows who revived the unit
- Add `CombatTag[] ArrivalTags` to `SpawnData`
- `Stat`, `StatBlock`, `Resource` and `ResourceEntry.CreateRuntime` take an optional owner to raise their events on. Without one they raise nothing
- **Breaking** `TagContainer` takes its owner in its constructor (`null` for one that raises nothing), and its events also reach the global bus
- Editor sandbox units (Effect Timeline, Firable Lab, Pipeline Tester) no longer raise on the global bus (`EventBus.ForwardsToGlobal`)
- **Breaking** Sphere, Box, Cone and Unit queries skip dead units by default (turn off Ignore Dead for revives)
- Everyone query's Alive Only renamed to Ignore Dead
- Queries skip despawned units, including ones still departing
- `UnitViewBinder` unbinds views when the unit is released instead of when it despawns
- Unit clears its tags when it's released instead of when it spawns
- Pooled units return to the pool after their departure finishes

### Performance

Compared with v0.2.0. Medians from `Tests/Performance`, Unity 6000.3 editor (Mono). Tag rows hold 8 tags.

| Operation | v0.2.0 | Unreleased | 
|---|---|---|
| Event raise, no listeners | 7.3 ns | 2.9 ns |
| Event raise, one handler | 15.2 ns | 4.5 ns |
| Event raise, ten handlers | 30.2 ns | 19.6 ns |
| `GameEvents.Raise` to a unit and the global bus | 22.3 ns | 9.6 ns |
| `TagContainer.Has`, held tag | 19.4 ns | 8.2 ns |
| `TagContainer.Has`, parent of a held tag | 226 ns | 8.3 ns |
| `TagContainer.Has`, tag not held | 235 ns | 6.2 ns |
| `TagContainer.HasAny`, 3 tags not held | 710 ns | 17.5 ns |
| `Unit.TryGet`, found | 21.2 ns | 8.7 ns |
| `Unit.TryGet`, not found | 18.9 ns | 7.1 ns |
| `GetStat` | 52.1 ns | 24.7 ns |
| `IStatProvider.GetValue` | 26.4 ns | 15.1 ns |
| Damage pipeline, all 10 built-in steps | 410 ns | 363 ns |
| Combat tick, 200 burning units | 33.3 µs | 26.2 µs |
| Resource tick, 200 units with 3 full resources | 195.2 µs | 179.6 µs |
| Regen tick, 400 resources with no owner | 47.6 µs | 34.0 µs |

### Fixed
- Spawning pooled unit threw `NullReferenceException`, because its tags didn't exist until `Awake`
- Pooled unit's starting tags were counted twice in first life
- `ReloadCompletedEvent` was raised before magazine refilled
- Effect Timeline: a Kill payload on host raises `DiedEvent`
- `EmitAtPayload` with Emit From Target started at target's forward vector instead of its position
- Arrays of building blocks no longer get cut off at 520px in the inspector
- Expand arrows on blocks in an array no longer overlap the list's drag handle
- Resources other than health no longer regenerate while their unit is dead
- Shield Absorb: hits on an empty shield now restart its Delay After Loss
- `PooledUnitSpawner.Spawn` allocated on every call

## [v0.2.0] - 2026-10-25

### Changed
- **Breaking** Removed `ChancePayload` (use `ConditionalPayload` ("If ... Else in menu) with `ChanceCondition`)
- **Breaking** Removed `invert` field on `HasTagCondition` (use `NotCondition` wrapper)
- **Breaking** Removed `ApplyToSourcePayload` and `ApplyToOwnerPayload`(payloads now have `Subject` field)
- **Breaking** Combined `EmitAtTarget` and `EmitFromSource` into a single `EmitAt`
- **Breaking** Combined `ApplyPayloadsBehavior`, `TickPayloadsBehavior`, and `RemovePayloadsBehavior` into single `PayloadsBehavior`
- **Breaking** Emissions all now use an array of emissions, removed `MultiEmission` (references must be re-assigned)
- **Breaking** Remove `count` field from `ProjectileEmission` (use `RepeatEmission` + `ProjectileEmission`)
- **Breaking** Combined `SelfQuery`, `OwnerQuery`, `DirectTargetQuery` into `UnitQuery`
- Renamed `EmitFromEmission` menu option to `Flow/Move Origin`
- Renamed `PayloadsEmission` menu option to `Payloads At Point`
- Added `DisplayName` field to `GameDefinition`, remove inherited classes' `Name` & `DisplayName` fields
- `IUnitComponent` now has default no-op methods (except for `Initialize`)

### Added
- Most payloads now have a `Subject` field, and added an `Owner` option
- Added a `Emissions.EmitAll(IEmission[], in DeliveryContext)` function
- Make names for `Subject` fields more consistent, add `FormerlySerializedAs` to prevent breaking changes
- Add `PointAt` function to DeliveryContext

### Fixed


## [v0.1.2] - 2026-10-24

### Added
- Reload on start/complete events on AmmoGate
- Raycast queries now check is unit is dead, add `bool ignoreDead`
- Add duplicate ID checker tool for GameDefinitions on the toolbar `Tools/CG Combat Framework/Validate Definition IDs`

### Fixed
- Package Manager now shows the changelog link (`changeLogUrl` → `changelogUrl` in `package.json`), and repository links point at the renamed `CGCombatFramework` repo
- `ChargesGate` can now `AddCharge` successfully
- Builds no longer broken from incorrect namespaces
- `ChainQuery` no longer infinitely jumps
- Fix some emissions and damage steps not being serialized
- Tickables that are pending removed are no longer ticked
- `CombatScheduler` now cleared when `EndSession` is called on `CombatServices`


## [v0.1.1] - 2026-10-24

### Changed
- **Breaking:** Built-in unit components (`HealthComponent`, `StatsComponent`, `StatusEffectsComponent`, `FirableLoadout`, `UnitViewBinder`) now implement the `IUnitComponent` lifecycle methods explicitly. Call `Initialize`, `Bind`, `Unbind`, `OnSpawned` and `OnDespawned` through `IUnitComponent` (normally `Unit` does this for you)
- **Breaking:** Internal bookkeeping is no longer public: `EventBus.Clear()`, `TagContainer.Clear()`, `CombatScheduler.Count`, and `UnitRegistry.AssignId` / `Add` / `Remove`
- **Breaking:** Removed `Unit.SetOwner()`
- Built-in components now use `[DisallowMultipleComponent]`

### Fixed
- `RigidbodyKnockback` and `UnitViewBinder` couldn't be added to GameObjects because their class names didn't match their file names
- `HealthComponent` now resets its death and regen state when a pooled unit respawns
- Removed a stray editor-only `using` in `UnitWatcher` that broke player builds

## [v0.1.0] - 2026-10-12

### Added
- Units:
    - capabilities
    - per-life IDs and handles
    - pooled spawning
    - registry
- Stats and resources:
    - modifiers
    - regen rules
    - max from stat
- Damage pipeline (including 10 built-in steps)
- Status effects:
    - stacking modes
    - pooled instances
    - behaviors
    - triggers
    - while conditions
- Firables:
    - 5 built-in fire modes
    - 6 built-in fire gates
    - deliveries
    - projectiles (arc, homing, ricochet)
- Building blocks:
    - payloads
    - queries
    - emissions
    - conditions
    - value scalers
- Presentation helpers:
    - IUnitView
    - UnitViewBinder
    - UnitWatcher
- Tests:
    - EditMode
    - PlayMode
    - Performance

[Unreleased]: https://github.com/Contradictive-Games/CGCombatFramework/compare/v0.3.3...HEAD
[v0.3.3]: https://github.com/Contradictive-Games/CGCombatFramework/compare/v0.3.2...v0.3.3
[v0.3.2]: https://github.com/Contradictive-Games/CGCombatFramework/compare/v0.3.1...v0.3.2
[v0.3.1]: https://github.com/Contradictive-Games/CGCombatFramework/compare/v0.3.0...v0.3.1
[v0.3.0]: https://github.com/Contradictive-Games/CGCombatFramework/compare/v0.2.0...v0.3.0
[v0.2.0]: https://github.com/Contradictive-Games/CGCombatFramework/compare/v0.1.2...v0.2.0
[v0.1.2]: https://github.com/Contradictive-Games/CGCombatFramework/compare/v0.1.1...v0.1.2
[v0.1.1]: https://github.com/Contradictive-Games/CGCombatFramework/compare/v0.1.0...v0.1.1
[v0.1.0]: https://github.com/Contradictive-Games/CGCombatFramework/releases/tag/v0.1.0
