using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace CG.CombatFramework.Tests
{
    public class ContextTests
    {
        private sealed class RecordingAction : IAction
        {
            public readonly List<ActionContext> Seen = new();
            public void Apply(in ActionContext ctx) => Seen.Add(ctx);
        }

        private sealed class FixedTargeting : ITargeting
        {
            public IUnit[] Units;

            public void FindTargets(in DeliveryContext ctx, HitCollector results)
            {
                for (int i = 0; i < Units.Length; i++) results.Add(Units[i], default, Units.Length - i);
            }
        }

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

        [Test]
        public void HitCollector_KeepsTheNearestHitPerUnit_AndIsCleanWhenReused()
        {
            const int k_Count = 200;
            var units = new FakeUnit[k_Count];
            for (int i = 0; i < k_Count; i++) units[i] = new FakeUnit($"Unit {i}");
            for (int round = 0; round < 3; round++)
            {
                int count = round == 1 ? 3 : k_Count;
                var hits = HitCollector.Rent();
                Assert.AreEqual(0, hits.Hits.Count);
                Assert.IsFalse(hits.Contains(units[0]));
                for (int i = 0; i < count; i++) Assert.IsTrue(hits.Add(units[i], default, 500f + i));
                for (int i = 0; i < count; i++) Assert.IsFalse(hits.Add(units[i], default, count - i));
                Assert.IsFalse(hits.Add(units[0], default, 900f), "a farther hit changes nothing");

                hits.SortByDistance();
                hits.SortByDistance();
                Assert.AreEqual(count, hits.Hits.Count);
                int seen = 0;
                foreach (var hit in hits.Hits)
                {
                    Assert.AreSame(units[count - 1 - seen], hit.Unit);
                    Assert.AreEqual(seen + 1f, hit.Distance);
                    seen++;
                }
                Assert.AreEqual(count, seen);
                HitCollector.Return(hits);
            }
            foreach (var unit in units) unit.Dispose();
        }

        [Test]
        public void Retarget_LeavesTheOriginalAlone_AndKeepsTheRest()
        {
            using var a = new FakeUnit("A");
            using var b = new FakeUnit("B");
            using var c = new FakeUnit("C");
            var random = new SeededGameRandom(1);
            var first = new HitData(Vector3.one, Vector3.up, Vector3.right, null, 2f);
            var second = new HitData(Vector3.zero, Vector3.down, Vector3.left, null, 7f);
            var ctx = new ActionContext(a, null, b, in first, power: 2f, stacks: 3, procDepth: 1, random: random, amount: 40f);

            var moved = ctx.Retarget(c, in second);
            Assert.AreSame(b, ctx.TargetUnit);
            Assert.AreEqual(2f, ctx.Hit.Distance);
            Assert.AreEqual(Vector3.one, ctx.Hit.Point);
            Assert.AreSame(c, moved.TargetUnit);
            Assert.AreEqual(7f, moved.Hit.Distance);
            Assert.AreEqual(Vector3.left, moved.Hit.Direction);
            Assert.AreSame(random, moved.Random);
            Assert.IsNull(ctx.Retarget(null, default).TargetUnit);
        }

        [Test]
        public void HitDelivery_GivesEachTargetItsOwnContext_AlsoWhenNested()
        {
            using var source = new FakeUnit("Source");
            using var near = new FakeUnit("Near");
            using var far = new FakeUnit("Far");
            var before = new RecordingAction();
            var nested = new RecordingAction();
            var after = new RecordingAction();
            var targeting = new FixedTargeting { Units = new IUnit[] { far, near } };
            var inner = TestRecipes.Configure(new DeliverAction(), ("deliveries", new IDelivery[] { TestRecipes.Hit(targeting, new IAction[] { nested }) }));
            var delivery = TestRecipes.Hit(targeting, new IAction[] { before, inner, after });

            var shot = new DeliveryContext(new ActionContext(source, null), default, Vector3.forward, default);
            delivery.Deliver(in shot);

            Assert.IsNull(shot.Action.TargetUnit);
            foreach (var seen in new[] { before.Seen, after.Seen })
            {
                Assert.AreEqual(2, seen.Count);
                Assert.AreSame(near, seen[0].TargetUnit);
                Assert.AreEqual(1f, seen[0].Hit.Distance);
                Assert.AreSame(far, seen[1].TargetUnit);
                Assert.AreEqual(2f, seen[1].Hit.Distance);
            }
            Assert.AreEqual(4, nested.Seen.Count);
            Assert.AreSame(near, nested.Seen[2].TargetUnit);
            Assert.AreSame(far, nested.Seen[3].TargetUnit);
        }

        [Test]
        public void Find_WorksOnACustomUnit()
        {
            using var unit = new FakeUnit("Custom");
            Assert.IsFalse(unit.Find<IHealth>(out var missing));
            Assert.IsNull(missing);
            var health = new FakeHealth { Owner = unit };
            unit.Add(health);
            Assert.IsTrue(unit.Find<IHealth>(out var found));
            Assert.AreSame(health, found);
        }
    }
}
