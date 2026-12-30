using NUnit.Framework;

namespace CG.CombatFramework.Tests
{
    public class BurstFireTests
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

        private Ability Make(int shotCount, float interval, params IFireGate[] gates)
        {
            var definition = assets.Make<AbilityDefinition>();
            definition.Mode = TestRecipes.Configure(new BurstFire(), ("shots", shotCount), ("interval", interval));
            definition.Gates = gates;
            definition.Deliveries = new IDelivery[] { shots };
            return new Ability(definition, owner);
        }

        [Test]
        public void Shots_AreSpacedByTheInterval()
        {
            var ability = Make(3, 0.25f);
            ability.Press();
            Assert.AreEqual(1, shots.Count, "first shot on press");
            ability.Tick(0.125f);
            Assert.AreEqual(1, shots.Count, "half an interval: nothing yet");
            ability.Tick(0.125f);
            Assert.AreEqual(2, shots.Count);
            ability.Tick(0.25f);
            Assert.AreEqual(3, shots.Count);
            ability.Tick(1f);
            Assert.AreEqual(3, shots.Count, "the burst is over");
            Assert.AreEqual(FiringPhase.Idle, ability.Phase);
        }

        [Test]
        public void ABurst_PaysItsGatesOnce()
        {
            var ability = Make(3, 0.25f, TestRecipes.Ammo(10));
            ability.Press();
            ability.Tick(1f);
            Assert.IsTrue(ability.TryGetGate<IReloadable>(out var magazine));
            Assert.AreEqual(3, shots.Count);
            Assert.AreEqual(9, magazine.Current);
        }

        [Test]
        public void ALongFrame_FiresTheShotsItOwesTogether()
        {
            var ability = Make(3, 0.25f);
            ability.Press();
            ability.Tick(0.6f); // more than two intervals in one update
            Assert.AreEqual(3, shots.Count);
        }
    }
}