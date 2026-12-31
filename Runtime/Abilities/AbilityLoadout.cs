using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace CG.CombatFramework
{
    [UnitPart("Ability Loadout", Description = "Slots that hold abilities, equipped when the unit spawns.", Color = "#39C5CF", Icon = "firemode", Order = -50)]
    [DisallowMultipleComponent]
    [AddComponentMenu(Globals.k_PACKAGE_NAME + "/Unit Components/Ability Loadout")]
    public sealed class AbilityLoadout : MonoBehaviour, IUnitComponent, ITickable
    {
        [System.Serializable]
        public struct SlotEntry
        {
            public AbilitySlot Slot;
            [FormerlySerializedAs("Firable")] public AbilityDefinition Ability;
        }

        [SerializeField] private SlotEntry[] startingLoadout = System.Array.Empty<SlotEntry>();
        [SerializeField, Tooltip("Tags that block every ability in this loadout, on top of each ability's own Blocked By. Stuns go here, silences usually go on the abilities")]
        private CombatTag[] blockedBy = System.Array.Empty<CombatTag>();

        private readonly Dictionary<AbilitySlot, Ability> equipped = new(ReferenceComparer<AbilitySlot>.Instance);
        private readonly ListenerList<Ability> ticked = new();
        private readonly List<AbilitySlot> slotBuffer = new();
        private GameEventHandler<TagAddedEvent> tagAdded;
        private IUnit owner;

        public IReadOnlyDictionary<AbilitySlot, Ability> Equipped => equipped;
        public Dictionary<AbilitySlot, Ability>.ValueCollection Abilities => equipped.Values;

#region IUnitComponent
        void IUnitComponent.Initialize(IUnit owner) => this.owner = owner;

        void IUnitComponent.Bind() => owner.Events.Subscribe(tagAdded ??= OnTagAdded);

        void IUnitComponent.Unbind() => owner.Events.Unsubscribe(tagAdded);

        void IUnitComponent.OnSpawned(in SpawnData data)
        {
            if(equipped.Count == 0)
            {
                EquipStartingLoadout();
                return;
            }
            foreach(var ability in equipped.Values)
            {
                ability.Reset();
                AddModifiers(ability);
            }
        }

        void IUnitComponent.OnDespawned(DespawnReason reason)
        {
            foreach(var ability in equipped.Values)
            {
                ability.Cancel();
            }
        }

#endregion


        public void EquipStartingLoadout()
        {
            UnequipAll();
            foreach(var entry in startingLoadout)
            {
                if(entry.Slot != null && entry.Ability != null)
                {
                    Equip(entry.Slot, entry.Ability);
                }
            }
        }

        public Ability Equip(AbilitySlot slot, AbilityDefinition definition)
        {
            if(slot == null) throw new System.ArgumentNullException(nameof(slot));
            Unequip(slot);
            if(definition == null) return null;

            var ability = new Ability(definition, owner) { LoadoutBlockedBy = blockedBy };
            equipped.Add(slot, ability);
            ticked.Add(ability);
            AddModifiers(ability);
            GameEvents.Raise(owner, new AbilityEquippedEvent(owner, slot, ability));
            return ability;
        }

        public void Unequip(AbilitySlot slot)
        {
            if(slot == null || !equipped.Remove(slot, out var ability)) return;
            ticked.Remove(ability);
            ability.Cancel();
            RemoveModifiers(ability);
            GameEvents.Raise(owner, new AbilityUnequippedEvent(owner, slot, ability));
        }

        private void AddModifiers(Ability ability)
        {
            var modifiers = ability.Definition.EquippedModifiers.OrEmpty();
            if(modifiers.Length == 0 || !owner.TryGet<IStatProvider>(out var stats)) return;
            stats.RemoveAllModifiersFromSource(ability);
            for(int i = 0; i < modifiers.Length; i++)
            {
                var modifier = modifiers[i];
                if(modifier == null || modifier.TargetStat == null) continue;
                stats.GetOrCreate(modifier.TargetStat).AddModifier(modifier.Create(ability));
            }
        }

        private void RemoveModifiers(Ability ability)
        {
            if(ability.Definition.EquippedModifiers.OrEmpty().Length == 0) return;
            if(owner.TryGet<IStatProvider>(out var stats)) stats.RemoveAllModifiersFromSource(ability);
        }
        
        public void UnequipAll()
        {
            slotBuffer.Clear();
            foreach(var ability in equipped.Keys)
            {
                slotBuffer.Add(ability);
            }
            foreach(var slot in slotBuffer)
            {
                Unequip(slot);
            }
        }

        public bool TryGet(AbilitySlot slot, out Ability ability)
        {
            ability = null;
            return !(slot is null) && equipped.TryGetValue(slot, out ability);
        }

        public void Press(AbilitySlot slot)
        {
            if(TryGet(slot, out var ability)) ability.Press();
        }
        public void Release(AbilitySlot slot)
        {
            if(TryGet(slot, out var ability)) ability.Release();
        }
        public bool Reload(AbilitySlot slot)
        {
            return TryGet(slot, out var ability) && ability.TryGetGate<IReloadable>(out var ammo) && ammo.Reload();
        }

        public void Tick(float deltaTime)
        {
            using var sample = CombatProfiler.Abilities.Auto();

            var abilities = ticked.Items;
            for(int i = 0; i < abilities.Length; i++)
            {
                abilities[i].Tick(deltaTime);
            }
        }

        private void OnTagAdded(in TagAddedEvent evt)
        {
            var abilities = ticked.Items;
            for(int i = 0; i < abilities.Length; i++)
            {
                abilities[i].InterruptIfBlocked();
            }
        }

    }
}
