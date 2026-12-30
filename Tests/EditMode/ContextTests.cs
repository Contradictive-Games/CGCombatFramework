using NUnit.Framework;

namespace CG.CombatFramework.Tests
{
    public class ContextTests
    {
        [Test]
        public void Retarget_ChangesOnlyTheTarget_AndNestedGoesDeeper()
        {
            using var a = new FakeUnit("A");
            using var b = new FakeUnit("B");
            using var c = new FakeUnit("C");
            var ctx = new ActionContext(a, null, b, default, power: 2f, stacks: 3, procDepth: 1, amount: 40f);

            var moved = ctx.Retarget(c, default);
            Assert.AreSame(a, moved.SourceUnit);
            Assert.AreSame(c, moved.TargetUnit);
            Assert.AreEqual(2f, moved.Power);
            Assert.AreEqual(3, moved.Stacks);
            Assert.AreEqual(1, moved.ProcDepth);
            Assert.AreEqual(40f, moved.Amount);

            Assert.AreEqual(2, ctx.Nested(c).ProcDepth);
            Assert.AreEqual(7, ctx.ForStacks(7).Stacks);
        }

        [Test]
        public void HitCollector_SortsNearestFirst_AndKeepsTiesInOrder()
        {
            const int k_Count = 70;
            var units = new FakeUnit[k_Count];
            var hits = new HitCollector();
            for (int i = 0; i < k_Count; i++)
            {
                units[i] = new FakeUnit($"Unit {i}");
                hits.Add(units[i], default, i * 37 % 10);
            }

            hits.SortByDistance();

            Assert.AreEqual(k_Count, hits.Hits.Count);
            for (int i = 1; i < k_Count; i++)
            {
                var before = hits.Hits[i - 1];
                var after = hits.Hits[i];
                Assert.LessOrEqual(before.Distance, after.Distance);
                if (before.Distance == after.Distance)
                    Assert.Less(System.Array.IndexOf(units, before.Unit), System.Array.IndexOf(units, after.Unit));
            }
            foreach (var unit in units) unit.Dispose();
        }
    }
}
