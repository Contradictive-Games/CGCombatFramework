using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CG.CombatFramework.Tests
{
    public class CrowdControlTests
    {
        private sealed class TagOwnerDelivery : IDelivery
        {
            public CombatTag Tag;
            public int Count;

            public void Deliver(in DeliveryContext ctx)
            {
                Count++;
                ctx.Action.SourceUnit.Tags.Add(Tag);
            }
        }

        private sealed class OldFireMode : IFireMode
        {
            public IFireModeState CreateState() => new State();

            private sealed class State : IFireModeState
            {
                private bool on;
                public FiringPhase Phase => on ? FiringPhase.Charging : FiringPhase.Idle;
                public void Press(IFireControl control) => on = true;
                public void Cancel(IFireControl control) => on = false;
            }
        }

        private TestAssets assets;
        private FakeUnit owner;
        private AbilityLoadout loadout;
        private CountingDelivery shots;
        private CombatTag control;
        private CombatTag stunned;
        private CombatTag silenced;
        private readonly List<FireBlockReason> blocked = new();
        private readonly List<FiringPhaseChangedEvent> phases = new();

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            owner = new FakeUnit("Owner");
            loadout = owner.AddUnitComponent<AbilityLoadout>();
            shots = new CountingDelivery();
            control = assets.Tag("Control");
            stunned = assets.Tag("Stunned", control);
            silenced = assets.Tag("Silenced");
            blocked.Clear();
            phases.Clear();
            owner.Events.Subscribe<FireBlockedEvent>((in FireBlockedEvent evt) => blocked.Add(evt.Reason));
            owner.Events.Subscribe<FiringPhaseChangedEvent>((in FiringPhaseChangedEvent evt) => phases.Add(evt));
        }

        [TearDown]
        public void TearDown()
        {
            owner.Dispose();
            assets.Dispose();
        }

        private Ability Equip(IFireMode mode, CombatTag[] blockedBy = null, IDelivery delivery = null, params IFireGate[] gates)
        {
            var definition = assets.Make<AbilityDefinition>();
            definition.Mode = mode;
            definition.Gates = gates;
            definition.BlockedBy = blockedBy;
            definition.Deliveries = new[] { delivery ?? shots };
            return loadout.Equip(assets.Make<AbilitySlot>(), definition);
        }

        private void BlockLoadout(params CombatTag[] tags) => TestAssets.Set(loadout, "blockedBy", tags);

        private FiringPhaseChangedEvent LastPhase => phases[phases.Count - 1];

        [Test]
        public void AbilityTag_BlocksOnlyThatAbility()
        {
            var spell = Equip(new SemiAutoFire(), new[] { silenced });
            var swing = Equip(new SemiAutoFire());
            owner.Tags.Add(silenced);
            spell.Press();
            Assert.AreEqual(0, shots.Count);
            CollectionAssert.AreEqual(new[] { FireBlockReason.Blocked }, blocked);
            Assert.IsTrue(spell.IsBlocked);
            Assert.IsFalse(spell.IsReady);
            swing.Press();
            Assert.AreEqual(1, shots.Count);

            owner.Tags.Remove(silenced);
            spell.Press();
            Assert.AreEqual(2, shots.Count);
        }

        [Test]
        public void LoadoutTag_BlocksEveryAbility_AndChildTagsCount()
        {
            BlockLoadout(control);
            var spell = Equip(new SemiAutoFire());
            var swing = Equip(new SemiAutoFire());
            owner.Tags.Add(stunned);
            spell.Press();
            swing.Press();
            Assert.AreEqual(0, shots.Count);
            Assert.AreEqual(2, blocked.Count);
        }

        [Test]
        public void ABlockedPress_PaysNothing()
        {
            BlockLoadout(stunned);
            var ability = Equip(new SemiAutoFire(), null, null, TestRecipes.Ammo(3));
            owner.Tags.Add(stunned);
            ability.Press();
            Assert.IsTrue(ability.TryGetGate<IReloadable>(out var ammo));
            Assert.AreEqual(3, ammo.Current);
        }

        [Test]
        public void Charge_IsInterrupted_AndDoesNotFire()
        {
            BlockLoadout(stunned);
            var ability = Equip(new ChargeFire(), null, null, TestRecipes.Cooldown(5f));
            ability.Press();
            loadout.Tick(0.5f);
            owner.Tags.Add(stunned);
            Assert.AreEqual(FiringPhase.Idle, ability.Phase);
            Assert.AreEqual(FiringEndReason.Interrupted, LastPhase.EndReason);
            Assert.AreEqual(0.5f, LastPhase.Elapsed, 0.001f);
            ability.Release();
            Assert.AreEqual(0, shots.Count);
            owner.Tags.Remove(stunned);
            Assert.IsTrue(ability.IsReady, "nothing was paid");
        }

        [Test]
        public void Burst_StopsAtTheStun()
        {
            var ability = Equip(TestRecipes.Configure(new BurstFire(), ("shots", 5), ("interval", 0.1f)), new[] { stunned });
            ability.Press();
            loadout.Tick(0.1f);
            Assert.AreEqual(2, shots.Count);
            owner.Tags.Add(stunned);
            loadout.Tick(1f);
            Assert.AreEqual(2, shots.Count);
            Assert.AreEqual(FiringEndReason.Interrupted, LastPhase.EndReason);
        }

        [Test]
        public void InterruptedChannel_ThatPaysAtTheEnd_StillPays()
        {
            BlockLoadout(stunned);
            var ability = Equip(TestRecipes.Channel(commit: ChannelCommit.OnEnd), null, null, TestRecipes.Cooldown(5f));
            ability.Press();
            loadout.Tick(0.25f);
            owner.Tags.Add(stunned);
            Assert.AreEqual(FiringEndReason.Interrupted, LastPhase.EndReason);
            Assert.IsTrue(ability.TryGetGate<ICooldown>(out var cooldown));
            Assert.AreEqual(5f, cooldown.Remaining, 0.001f);
        }

        [Test]
        public void UnrelatedTags_InterruptNothing()
        {
            BlockLoadout(stunned);
            var ability = Equip(TestRecipes.Channel());
            ability.Press();
            owner.Tags.Add(silenced);
            owner.Tags.Add(control);
            Assert.AreEqual(FiringPhase.Channeling, ability.Phase);
        }

        [Test]
        public void HeldFullAuto_PausesAndCarriesOn()
        {
            BlockLoadout(stunned);
            var ability = Equip(new FullAutoFire());
            ability.Press();
            loadout.Tick(0.1f);
            Assert.AreEqual(2, shots.Count);
            owner.Tags.Add(stunned);
            loadout.Tick(0.1f);
            Assert.AreEqual(2, shots.Count);
            Assert.AreEqual(FiringPhase.Firing, ability.Phase);
            owner.Tags.Remove(stunned);
            loadout.Tick(0.1f);
            Assert.AreEqual(3, shots.Count);
        }

        [Test]
        public void ABurstThatStunsItsOwner_StopsAfterTheFirstShot()
        {
            BlockLoadout(stunned);
            var delivery = new TagOwnerDelivery { Tag = stunned };
            var ability = Equip(TestRecipes.Configure(new BurstFire(), ("shots", 3), ("interval", 0.1f)), null, delivery);
            ability.Press();
            loadout.Tick(1f);
            Assert.AreEqual(1, delivery.Count);
            Assert.AreEqual(FiringPhase.Idle, ability.Phase);
            Assert.AreEqual(2, phases.Count);
        }

        [Test]
        public void AChannelStunnedByItsOwnPulse_RaisesOneEnd()
        {
            BlockLoadout(stunned);
            var delivery = new TagOwnerDelivery { Tag = stunned };
            var ability = Equip(TestRecipes.Configure(TestRecipes.Channel(), ("pulseOnStart", false)), null, delivery);
            ability.Press();
            loadout.Tick(0.25f);
            Assert.AreEqual(1, delivery.Count);
            Assert.AreEqual(2, phases.Count);
            Assert.AreEqual(FiringEndReason.Interrupted, LastPhase.EndReason);
            Assert.AreEqual(FiringPhase.Channeling, LastPhase.Previous);
        }

        [Test]
        public void ACustomModeWithoutInterrupt_IsCancelled_AndReportsInterrupted()
        {
            var ability = Equip(new OldFireMode(), new[] { stunned });
            ability.Press();
            owner.Tags.Add(stunned);
            Assert.AreEqual(FiringPhase.Idle, ability.Phase);
            Assert.AreEqual(FiringEndReason.Interrupted, LastPhase.EndReason);
        }

        [Test]
        public void AnAbilityUnequippedByTheInterrupt_IsSafe()
        {
            BlockLoadout(stunned);
            Equip(TestRecipes.Channel()).Press();
            Equip(TestRecipes.Channel()).Press();
            bool unequipping = false;
            owner.Events.Subscribe<FiringPhaseChangedEvent>((in FiringPhaseChangedEvent evt) =>
            {
                if (unequipping) return;
                unequipping = true;
                loadout.UnequipAll();
            });
            Assert.DoesNotThrow(() => owner.Tags.Add(stunned));
            Assert.AreEqual(0, loadout.Equipped.Count);
        }

        [Test]
        public void Interrupt_WhileIdle_DoesNothing()
        {
            var ability = Equip(TestRecipes.Channel(commit: ChannelCommit.OnEnd), null, null, TestRecipes.Cooldown(5f));
            ability.Interrupt();
            Assert.AreEqual(0, phases.Count);
            Assert.IsTrue(ability.IsReady);
        }

        [Test]
        public void AfterUnbind_TagsAreNoLongerWatched()
        {
            BlockLoadout(stunned);
            var ability = Equip(TestRecipes.Channel());
            ability.Press();
            ((IUnitComponent)loadout).Unbind();
            owner.Tags.Add(stunned);
            Assert.AreEqual(FiringPhase.Channeling, ability.Phase);
            ((IUnitComponent)loadout).Bind();
        }

        [Test]
        public void CheckingAndInterrupting_MakesNoGarbage()
        {
            BlockLoadout(stunned, silenced);
            var unit = new FakeUnit("Quiet");
            try
            {
                var quiet = unit.AddUnitComponent<AbilityLoadout>();
                TestAssets.Set(quiet, "blockedBy", new[] { stunned });
                var definition = assets.Make<AbilityDefinition>();
                definition.Mode = TestRecipes.Channel();
                definition.Deliveries = new IDelivery[] { shots };
                var ability = quiet.Equip(assets.Make<AbilitySlot>(), definition);

                void Cycle()
                {
                    ability.Press();
                    quiet.Tick(0.1f);
                    unit.Tags.Add(stunned);
                    ability.Press();
                    unit.Tags.Remove(stunned);
                }

                Cycle();
                Assert.That(() => Cycle(), Is.Not.AllocatingGCMemory());
            }
            finally
            {
                unit.Dispose();
            }
        }
    }
}
