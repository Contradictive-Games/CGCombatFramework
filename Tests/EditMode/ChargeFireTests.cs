using NUnit.Framework;

namespace CG.CombatFramework.Tests
{
    public class ChargeFireTests
    {
        private TestAssets assets;
        private FakeUnit owner;
        private CountingDelivery shots;

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            owner = new FakeUnit("Owner");
            shots = new CountingDelivery();
        }

        [TearDown]
        public void TearDown()
        {
            owner.Dispose();
            assets.Dispose();
        }

        private Ability Make(bool fireWhenFull = true, float minimumCharge = 0.2f, params IFireGate[] gates)
        {
            var definition = assets.Make<AbilityDefinition>();
            definition.Mode = TestRecipes.Configure(new ChargeFire(), ("maxChargeTime", 1f), ("minimumCharge", minimumCharge), ("fireWhenFull", fireWhenFull));
            definition.Gates = gates;
            definition.Deliveries = new IDelivery[] { shots };
            return new Ability(definition, owner);
        }

        [Test]
        public void Release_FiresWithPowerEqualToTheCharge()
        {
            var ability = Make();
            ability.Press();
            Assert.AreEqual(FiringPhase.Charging, ability.Phase);
            ability.Tick(0.5f);
            ability.Release();
            Assert.AreEqual(1, shots.Count);
            Assert.AreEqual(0.5f, shots.LastPower, 0.001f);
            Assert.AreEqual(FiringPhase.Idle, ability.Phase);
        }

        [Test]
        public void Release_BelowTheMinimum_Cancels()
        {
            var ability = Make();
            ability.Press();
            ability.Tick(0.1f);
            ability.Release();
            Assert.AreEqual(0, shots.Count);
            Assert.AreEqual(FiringPhase.Idle, ability.Phase);
        }

        [TestCase(true, 1)]
        [TestCase(false, 0)]
        public void AFullCharge_FiresByItself_WhenAsked(bool fireWhenFull, int expectedShots)
        {
            var ability = Make(fireWhenFull);
            ability.Press();
            ability.Tick(2f);
            Assert.AreEqual(expectedShots, shots.Count);
            if (fireWhenFull) return;

            Assert.AreEqual(1f, ability.Progress01, "holds at full");
            ability.Release();
            Assert.AreEqual(1, shots.Count);
            Assert.AreEqual(1f, shots.LastPower, 0.001f);
        }

        [Test]
        public void ABlockedGate_StopsTheChargeFromStarting()
        {
            var ability = Make(true, 0.2f, TestRecipes.Cooldown(5f));
            ability.Press();
            ability.Tick(1f);
            ability.Press();
            Assert.AreEqual(1, shots.Count);
            Assert.AreEqual(FiringPhase.Idle, ability.Phase, "on cooldown, so it never started charging");
        }
    }
}
