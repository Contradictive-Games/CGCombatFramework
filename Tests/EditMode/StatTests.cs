using NUnit.Framework;

namespace CG.CombatFramework.Tests
{
    public class StatTests
    {
        private TestAssets assets;

        [SetUp] public void SetUp() => assets = new TestAssets();
        [TearDown] public void TearDown() => assets.Dispose();

        [Test]
        public void Modifiers_ApplyFlatThenPercentAddThenPercentMult()
        {
            var stat = new Stat(assets.Stat("Damage"), 100f);
            stat.AddModifier(new StatModifier(10f, StatModifierType.Flat, null));
            stat.AddModifier(new StatModifier(0.2f, StatModifierType.PercentAdd, null));
            stat.AddModifier(new StatModifier(0.5f, StatModifierType.PercentMult, null));
            Assert.That(stat.Value, Is.EqualTo(198f).Within(0.001f));
        }

        [Test]
        public void RemoveAllFromSource_RestoresTheBaseValue()
        {
            var source = new object();
            var stat = new Stat(assets.Stat("Damage"), 50f);
            stat.AddModifier(new StatModifier(5f, StatModifierType.Flat, source));
            stat.AddModifier(new StatModifier(5f, StatModifierType.Flat, source));
            Assert.AreEqual(60f, stat.Value);
            Assert.AreEqual(2, stat.RemoveAllModifiersFromSource(source));
            Assert.AreEqual(50f, stat.Value);
        }

        [Test]
        public void StatBlock_WithoutProfile_CreatesStatsAtTheirDefault()
        {
            var block = new StatBlock(null);
            Assert.AreEqual(1.5f, block.GetOrCreate(assets.Stat("Haste", 1.5f)).Value);
        }

        [Test]
        public void StatBlock_OnlyFindsItsOwnStats_WhenManyTypesExist()
        {
            var types = new StatType[50];
            for (int i = 0; i < types.Length; i++) types[i] = assets.Stat($"Stat {i}", i);
            var even = new StatBlock(null);
            var last = new StatBlock(null);
            last.GetOrCreate(types[49]);
            for (int i = 0; i < types.Length; i += 2) even.GetOrCreate(types[i]);

            for (int i = 0; i < types.Length; i++)
            {
                Assert.AreEqual(i % 2 == 0 ? i : -1f, even.GetValue(types[i], -1f));
                Assert.AreEqual(i % 2 == 0, even.TryGetStat(types[i], out _));
                Assert.AreEqual(i == 49, last.TryGetStat(types[i], out _));
            }
            Assert.AreEqual(-1f, even.GetValue(assets.Stat("Made Later"), -1f));
            Assert.AreEqual(-1f, even.GetValue(null, -1f));
            Assert.AreSame(even.GetOrCreate(types[4]), even.GetOrCreate(types[4]));
        }
    }
}
