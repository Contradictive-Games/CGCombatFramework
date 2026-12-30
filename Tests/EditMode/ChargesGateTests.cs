using System.Collections.Generic;
using NUnit.Framework;

namespace CG.CombatFramework.Tests
{
    public class ChargesGateTests
    {
        private TestAssets assets;
        private FakeUnit owner;
        private CountingDelivery shots;
        private readonly List<FireBlockReason> blocked = new();

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            owner = new FakeUnit("Owner");
            shots = new CountingDelivery();
            blocked.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            owner.Dispose();
            assets.Dispose();
        }

        private Ability Make(params IFireGate[] gates)
        {
            var definition = assets.Make<AbilityDefinition>();
            definition.Gates = gates;
            definition.Deliveries = new IDelivery[] { shots };
            var ability = new Ability(definition, owner);
            owner.Events.Subscribe<FireBlockedEvent>((in FireBlockedEvent e) =>
            {
                if (e.Ability == ability) blocked.Add(e.Reason);
            });
            return ability;
        }

        private static IChargeCounter Counter(Ability ability)
        {
            Assert.IsTrue(ability.TryGetGate<IChargeCounter>(out var counter));
            return counter;
        }

        [Test]
        public void SpendsEveryCharge_ThenBlocks()
        {
            var ability = Make(TestRecipes.Charges(2, 1f));
            for (int i = 0; i < 3; i++) ability.Press();
            Assert.AreEqual(2, shots.Count);
            Assert.AreEqual(FireBlockReason.NoCharges, blocked[0]);
        }

        [Test]
        public void Refills_OneChargeAtATime()
        {
            var ability = Make(TestRecipes.Charges(2, 1f));
            ability.Press();
            ability.Press();
            ability.Tick(1.5f);
            Assert.AreEqual(1, Counter(ability).Charges);
            Assert.AreEqual(0.5f, Counter(ability).RechargeProgress01, 0.001f);
            ability.Tick(0.5f);
            Assert.AreEqual(2, Counter(ability).Charges);
        }

        [Test]
        public void RechargeRateStat_SpeedsItUp()
        {
            var rate = assets.Stat("RechargeRate", 1f);
            owner.Stats.GetOrCreate(rate).SetBaseValue(2f);
            var ability = Make(TestRecipes.Charges(2, 1f, rate));
            ability.Press();
            ability.Tick(0.5f);
            Assert.AreEqual(2, Counter(ability).Charges);
        }

        [Test]
        public void Reset_RefillsEverything()
        {
            var ability = Make(TestRecipes.Charges(3, 10f));
            ability.Press();
            ability.Press();
            ability.Reset();
            Assert.AreEqual(3, Counter(ability).Charges);
        }
    }
}