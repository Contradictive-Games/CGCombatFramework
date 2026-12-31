using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CG.CombatFramework.Tests
{
    public class CombatRegressionTests
    {
        private TestAssets assets;
        private ManualTickSource ticks;
        private FakeUnit host;
        private FakeUnit enemy;
        private FakeHealth health;
        private StatusEffectsComponent effects;
        private CountingAction probe;

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            ticks = new ManualTickSource();
            CombatServices.TickSource = ticks;
            host = new FakeUnit("Host");
            enemy = new FakeUnit("Enemy");
            health = new FakeHealth { Owner = host };
            host.Add(health);
            effects = host.AddUnitComponent<StatusEffectsComponent>();
            probe = new CountingAction();
        }

        [TearDown]
        public void TearDown()
        {
            CombatScheduler.Clear();
            host.Dispose();
            enemy.Dispose();
            CombatServices.TickSource = null;
            assets.Dispose();
        }

        [TestCase(MaxChangePolicy.KeepCurrent, 150f, 150f)]
        [TestCase(MaxChangePolicy.GainTheIncrease, 60f, 110f)]
        [TestCase(MaxChangePolicy.KeepPercent, 75f, 100f)]
        public void GainingAStack_ChangesTheMaxOnce(MaxChangePolicy policy, float before, float after)
        {
            var stat = assets.Stat("MaxHealth", 100f);
            var pool = new Resource(null, 100f, policy: policy, owner: host);
            pool.BindMaxStat(host.Stats.GetOrCreate(stat));
            pool.ResetTo(100f);
            var buff = assets.Effect("Fortify", maxStacks: 3, behaviors: TestRecipes.Modifier(stat, 50f, StatModifierType.Flat, true));

            effects.Apply(buff, host);
            pool.Set(before);
            effects.Apply(buff, host);
            Assert.AreEqual(200f, pool.Max);
            Assert.AreEqual(after, pool.Current, 0.01f);

            effects.RemoveAll(buff);
            Assert.AreEqual(100f, pool.Max);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Dying_InterruptsTheFireMode(bool charge)
        {
            var definition = assets.Make<AbilityDefinition>();
            definition.Mode = charge ? TestRecipes.Configure(new ChargeFire(), ("fireWhenFull", false)) : (IFireMode)new FullAutoFire();
            var ability = new Ability(definition, host);
            var reasons = new List<FiringEndReason>();
            host.Events.Subscribe<FiringPhaseChangedEvent>((in FiringPhaseChangedEvent e) => reasons.Add(e.EndReason));

            ability.Press();
            health.Kill(default);
            ability.Tick(0.1f);

            Assert.AreEqual(FiringPhase.Idle, ability.Phase);
            Assert.AreEqual(FiringEndReason.Interrupted, reasons[reasons.Count - 1]);
        }

        [Test]
        public void Cancel_StopsOneSchedule()
        {
            var ctx = new ActionContext(host, null);
            int key = CombatScheduler.Schedule(1f, new IAction[] { probe }, in ctx);
            CombatScheduler.Schedule(1f, new IAction[] { probe }, in ctx);

            Assert.IsTrue(CombatScheduler.Cancel(key));
            Assert.IsFalse(CombatScheduler.Cancel(key));
            ticks.Run(1.1f);
            Assert.AreEqual(1, probe.Count);
        }

        [Test]
        public void CancelFrom_StopsOnlyThatUnitsSchedules()
        {
            CombatScheduler.Schedule(1f, new IAction[] { probe }, new ActionContext(host, null));
            CombatScheduler.Schedule(1f, new IAction[] { probe }, new ActionContext(host, null));
            CombatScheduler.Schedule(1f, new IAction[] { probe }, new ActionContext(enemy, null));

            Assert.AreEqual(2, CombatScheduler.CancelFrom(host));
            ticks.Run(1.1f);
            Assert.AreEqual(1, probe.Count);
        }

        [TestCase(true, 0)]
        [TestCase(false, 1)]
        public void Delay_CanBeCancelledByTheSourcesDeath(bool cancelIfSourceDies, int expected)
        {
            var delay = TestRecipes.Configure(new DelayAction(), ("delay", 1f), ("cancelIfSourceDies", cancelIfSourceDies), ("actions", new IAction[] { probe }));
            delay.Apply(new ActionContext(host, null, enemy));
            health.Kill(default);
            ticks.Run(1.1f);
            Assert.AreEqual(expected, probe.Count);
        }

        [Test]
        public void EquippedModifiers_LastWhileEquipped()
        {
            var stat = assets.Stat("Armor", 10f);
            var modifier = assets.Make<StatModifierDefinition>();
            modifier.TargetStat = stat;
            modifier.Value = 5f;
            var gun = assets.Make<AbilityDefinition>();
            gun.EquippedModifiers = new[] { modifier };
            var slot = assets.Make<AbilitySlot>();
            var loadout = host.AddUnitComponent<AbilityLoadout>();

            loadout.Equip(slot, gun);
            Assert.AreEqual(15f, host.Stats.GetValue(stat));

            host.Despawn();
            host.Stats.ResetToProfile();
            host.Spawn();
            Assert.AreEqual(15f, host.Stats.GetValue(stat));

            loadout.Unequip(slot);
            Assert.AreEqual(10f, host.Stats.GetValue(stat));
        }

        [Test]
        public void OnFired_CanBeLimitedToOneAbility()
        {
            var gun = new Ability(assets.Make<AbilityDefinition>(), host);
            var other = new Ability(assets.Make<AbilityDefinition>(), host);
            Wear(new OnFiredTrigger(), ("ability", gun.Definition));
            other.Press();
            gun.Press();
            Assert.AreEqual(1, probe.Count);
        }

        [Test]
        public void OnReloaded_RunsWhenTheReloadEnds()
        {
            var definition = assets.Make<AbilityDefinition>();
            definition.Gates = new IFireGate[] { TestRecipes.Ammo(3) };
            var gun = new Ability(definition, host);
            Wear(new OnReloadedTrigger(), ("ability", definition));
            gun.Press();
            gun.TryGetGate<IReloadable>(out var magazine);
            magazine.Reload();
            Assert.AreEqual(0, probe.Count);
            gun.Tick(5f);
            Assert.AreEqual(1, probe.Count);
        }

        [Test]
        public void OnHealed_PassesTheHealerAndAmount()
        {
            Wear(new OnHealedTrigger(), ("minimumHeal", 5f));
            health.ApplyHeal(4f, new ActionContext(enemy, null, host));
            health.ApplyHeal(12f, new ActionContext(enemy, null, host));
            Assert.AreEqual(1, probe.Count);
            Assert.AreEqual(12f, probe.Last.Amount);
            Assert.AreSame(enemy, probe.Last.TargetUnit);
        }

        [Test]
        public void OnResourceDepleted_RunsForItsResourceOnly()
        {
            var shield = assets.Make<ResourceType>("Shield");
            var mana = assets.Make<ResourceType>("Mana");
            Wear(new OnResourceDepletedTrigger(), ("resource", shield));
            foreach (var type in new[] { mana, shield })
            {
                var pool = new Resource(type, 10f, owner: host);
                pool.ResetTo(10f);
                pool.Remove(10f, ChangeReason.Damage, new ActionContext(enemy, null, host));
            }
            Assert.AreEqual(1, probe.Count);
            Assert.AreSame(enemy, probe.Last.TargetUnit);
        }

        [Test]
        public void OnEffectApplied_IgnoresItselfAndRefreshes()
        {
            Wear(new OnEffectAppliedTrigger());
            Assert.AreEqual(0, probe.Count);
            var slow = assets.Effect("Slow");
            effects.Apply(slow, enemy);
            effects.Apply(slow, enemy);
            Assert.AreEqual(1, probe.Count);
            Assert.AreSame(enemy, probe.Last.TargetUnit);
        }

        [Test]
        public void OnEffectApplied_ThatAppliesEffects_DoesNotLoop()
        {
            var again = TestRecipes.Configure(new ApplyStatusEffectAction(), ("effect", assets.Effect("Slow")), ("subject", Subject.Source));
            var trigger = TestRecipes.Configure(new OnEffectAppliedTrigger(), ("newOnly", false), ("actions", new IAction[] { again, probe }));
            effects.Apply(assets.Effect("Armor", duration: 0f, behaviors: trigger), host);
            effects.Apply(assets.Effect("Burn"), enemy);
            Assert.AreEqual(1, probe.Count);
        }

        [Test]
        public void OnEffectRemoved_RunsWhenAnEffectExpires()
        {
            var slow = assets.Effect("Slow", duration: 1f);
            Wear(new OnEffectRemovedTrigger(), ("effectType", slow));
            effects.Apply(slow, enemy);
            effects.Tick(1.1f);
            Assert.AreEqual(1, probe.Count);
        }

        [Test]
        public void OnTagAdded_MatchesChildTags()
        {
            var state = assets.Tag("State");
            Wear(new OnTagAddedTrigger(), ("tag", state));
            host.Tags.Add(assets.Tag("Other"));
            host.Tags.Add(assets.Tag("Stunned", state));
            Assert.AreEqual(1, probe.Count);
        }

        [Test]
        public void GainingAStack_MakesNoGarbage()
        {
            var stat = assets.Stat("Damage", 10f);
            var buff = assets.Effect("Fury", maxStacks: 50, behaviors: TestRecipes.Modifier(stat, 1f, StatModifierType.Flat, true));
            for (int i = 0; i < 3; i++) effects.Apply(buff, host);
            Assert.That(() => { effects.Apply(buff, host); }, Is.Not.AllocatingGCMemory());
            Assert.AreEqual(14f, host.Stats.GetValue(stat));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LoadoutActions_OnEverySlot_MakeNoGarbage(bool ammo)
        {
            var loadout = host.AddUnitComponent<AbilityLoadout>();
            for (int i = 0; i < 3; i++) loadout.Equip(assets.Make<AbilitySlot>(), assets.Make<AbilityDefinition>());
            var action = ammo ? (IAction)new AddAmmoAction() : new ReduceCooldownAction();
            var ctx = new ActionContext(host, null, host);
            action.Apply(in ctx);
            Assert.That(() => action.Apply(in ctx), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void RandomCooldown_MakesNoGarbage()
        {
            var loadout = host.AddUnitComponent<AbilityLoadout>();
            for (int i = 0; i < 3; i++)
            {
                var definition = assets.Make<AbilityDefinition>();
                definition.Gates = new IFireGate[] { TestRecipes.Cooldown(100f) };
                loadout.Equip(assets.Make<AbilitySlot>(), definition).Press();
            }
            var action = TestRecipes.Configure(new ReduceCooldownAction(), ("pick", CooldownPick.RandomCooling));
            var ctx = new ActionContext(host, null, host);
            action.Apply(in ctx);
            Assert.That(() => action.Apply(in ctx), Is.Not.AllocatingGCMemory());
        }

        private void Wear<T>(T trigger, params (string field, object value)[] settings) where T : class, IStatusEffectBehavior
        {
            TestRecipes.Configure(trigger, settings);
            TestAssets.Set(trigger, "actions", new IAction[] { probe });
            effects.Apply(assets.Effect("Item", duration: 0f, behaviors: trigger), host);
        }
    }
}
