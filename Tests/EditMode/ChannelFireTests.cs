using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace CG.CombatFramework.Tests
{
    public class ChannelFireTests
    {
        private TestAssets assets;
        private FakeUnit owner;
        private CountingDelivery pulses;
        private readonly List<FiringPhaseChangedEvent> events = new();

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            owner = new FakeUnit("Owner");
            pulses = new CountingDelivery();
            events.Clear();
            owner.Events.Subscribe<FiringPhaseChangedEvent>(Record);
        }

        [TearDown]
        public void TearDown()
        {
            owner.Dispose();
            assets.Dispose();
        }

        private void Record(in FiringPhaseChangedEvent evt) => events.Add(evt);
        private FiringPhaseChangedEvent LastEvent => events[events.Count - 1];

        private Ability Make(ChannelFire channel, IFireGate[] gates)
        {
            var definition = assets.Make<AbilityDefinition>();
            definition.Mode = channel;
            definition.Gates = gates;
            definition.Deliveries = new IDelivery[] { pulses };
            return new Ability(definition, owner);
        }

        private static void Tick(Ability ability, int times, float deltaTime = 0.25f)
        {
            for (int i = 0; i < times; i++) ability.Tick(deltaTime);
        }

        [Test]
        public void PulsesOnStart_ThenEveryInterval()
        {
            var ability = Make(TestRecipes.Channel(), default);
            ability.Press();
            Tick(ability, 4);
            Assert.AreEqual(5, pulses.Count);
            Assert.AreEqual(FiringPhase.Channeling, ability.Phase);
            Assert.AreEqual(1, events.Count);
            Assert.AreEqual(FiringPhase.Idle, events[0].Previous);
            Assert.AreEqual(FiringPhase.Channeling, events[0].Current);
            Assert.AreEqual(FiringEndReason.None, events[0].EndReason);
        }

        [Test]
        public void Release_EndsTheChannel()
        {
            var ability = Make(TestRecipes.Channel(), default);
            ability.Press();
            Tick(ability, 1);
            ability.Release();
            Tick(ability, 4);
            Assert.AreEqual(2, pulses.Count);
            Assert.AreEqual(FiringPhase.Idle, ability.Phase);
            Assert.AreEqual(FiringEndReason.Released, LastEvent.EndReason);
        }

        [Test]
        public void Completes_AtMaxDuration()
        {
            var ability = Make(TestRecipes.Channel(maxDuration: 1f), default);
            ability.Press();
            Tick(ability, 4);
            Assert.AreEqual(5, pulses.Count, "the pulse on the final update still runs");
            Assert.AreEqual(FiringEndReason.Completed, LastEvent.EndReason);
            Assert.AreEqual(FiringPhase.Idle, ability.Phase);
        }

        [Test]
        public void EveryPulse_EndsWhenItCantPay()
        {
            var ability = Make(TestRecipes.Channel(commit: ChannelCommit.EveryPulse), new[] { TestRecipes.Ammo(3) });
            ability.Press();
            Tick(ability, 5);
            Assert.AreEqual(3, pulses.Count);
            Assert.AreEqual(FiringEndReason.Interrupted, LastEvent.EndReason);
        }

        [Test]
        public void OnEnd_StartsTheCooldownWhenTheChannelEnds()
        {
            var ability = Make(TestRecipes.Channel(commit: ChannelCommit.OnEnd), new[] { TestRecipes.Cooldown(5f) });
            ability.Press();
            Tick(ability, 2);
            Assert.AreEqual(0f, ability.Gates[0].Fill01, "nothing is paid while channeling");
            ability.Release();
            Assert.AreEqual(1f, ability.Gates[0].Fill01);
        }

        [Test]
        public void Cancel_NeverPaysOnEnd()
        {
            var ability = Make(TestRecipes.Channel(commit: ChannelCommit.OnEnd), new[] { TestRecipes.Cooldown(5f) });
            ability.Press();
            ability.Cancel();
            Assert.AreEqual(0f, ability.Gates[0].Fill01);
            Assert.AreEqual(FiringEndReason.Cancelled, LastEvent.EndReason);
        }

        [Test]
        public void Breaks_WhenAKeepChannelingConditionFails()
        {
            var stunned = assets.Tag("State.Stunned");
            var not = TestRecipes.Not(
                TestRecipes.HasTag(stunned, Subject.Source
                ));
            var ability = Make(TestRecipes.Channel(keepChannelingWhile: new[] { not }), default);
            ability.Press();
            owner.Tags.Add(stunned);
            Tick(ability, 1);
            Assert.AreEqual(1, pulses.Count);
            Assert.AreEqual(FiringEndReason.Interrupted, LastEvent.EndReason);
        }

        [Test]
        public void Power_FollowsTheCurve()
        {
            var channel = TestRecipes.Channel();
            TestAssets.Set(channel, "powerOverTime", AnimationCurve.Linear(0f, 1f, 1f, 2f));
            var ability = Make(channel, default);
            ability.Press();
            Assert.AreEqual(1f, pulses.LastPower, 0.001f);
            Tick(ability, 4);
            Assert.AreEqual(2f, pulses.LastPower, 0.001f);
        }
    }
}
