using NUnit.Framework;

namespace CG.CombatFramework.Tests
{
    public class CombatTimeTests
    {
        [TearDown]
        public void TearDown()
        {
            CombatScheduler.Clear();
            CombatServices.UnpauseAll();
            CombatServices.TickSource = null;
        }

        [Test]
        public void Time_AdvancesWithTheTickSource_AndPausesWithCombat()
        {
            var ticks = new ManualTickSource();
            CombatServices.TickSource = ticks;
            float start = CombatServices.Time;

            ticks.Step(0.5f);
            Assert.AreEqual(start + 0.5f, CombatServices.Time, 0.0001f);

            CombatServices.Pause(this);
            ticks.Step(0.5f);
            Assert.AreEqual(start + 0.5f, CombatServices.Time, 0.0001f);
        }

        [Test]
        public void Time_MovesWithTheTickSource_WhenItIsSwappedOrCleared()
        {
            var first = new ManualTickSource();
            var second = new ManualTickSource();
            CombatServices.TickSource = first;
            CombatServices.TickSource = second;
            CombatServices.TickSource = second;
            float start = CombatServices.Time;

            first.Step(1f);
            Assert.AreEqual(start, CombatServices.Time, "the old source no longer drives the clock");
            Assert.AreEqual(0, first.Count);
            Assert.AreEqual(1, second.Count, "assigning the same source twice registers the clock once");

            second.Step(1f);
            Assert.AreEqual(start + 1f, CombatServices.Time, 0.0001f);

            CombatServices.TickSource = null;
            second.Step(1f);
            Assert.AreEqual(start + 1f, CombatServices.Time, 0.0001f);
            Assert.AreEqual(0, second.Count);
        }

        [Test]
        public void Schedule_IsDueOnCombatTime_AndWaitsWhilePaused()
        {
            var ticks = new ManualTickSource();
            CombatServices.TickSource = ticks;
            ticks.Step(5f);
            var probe = new CountingAction();
            CombatScheduler.Schedule(1f, new IAction[] { probe }, new ActionContext(null, null));

            ticks.Step(0.9f);
            Assert.AreEqual(0, probe.Count);

            CombatServices.Pause(this);
            ticks.Step(5f);
            Assert.AreEqual(0, probe.Count);

            CombatServices.Unpause(this);
            ticks.Step(0.2f);
            Assert.AreEqual(1, probe.Count);
        }

        [Test]
        public void Schedule_RunsEachWhenDue_WhateverTheOrder()
        {
            var ticks = new ManualTickSource();
            CombatServices.TickSource = ticks;
            var probes = new CountingAction[40];
            for (int i = 0; i < probes.Length; i++)
            {
                probes[i] = new CountingAction();
                CombatScheduler.Schedule(1f + i * 7 % 40, new IAction[] { probes[i] }, new ActionContext(null, null));
            }

            for (int second = 0; second <= 40; second++)
            {
                ticks.Step(second == 0 ? 0.5f : 1f);
                for (int i = 0; i < probes.Length; i++)
                {
                    Assert.AreEqual(i * 7 % 40 < second ? 1 : 0, probes[i].Count, $"action {i} after {second + 0.5f}s");
                }
            }
            Assert.AreEqual(0, CombatScheduler.Count);
        }

        [Test]
        public void Schedule_FromAScheduledAction_StillRuns()
        {
            var ticks = new ManualTickSource();
            CombatServices.TickSource = ticks;
            var probe = new CountingAction();
            var inner = TestRecipes.Configure(new DelayAction(), ("delay", 1f), ("actions", new IAction[] { probe }));
            CombatScheduler.Schedule(1f, new IAction[] { inner }, new ActionContext(null, null));
            CombatScheduler.Schedule(10f, new IAction[] { new CountingAction() }, new ActionContext(null, null));

            ticks.Step(1.1f);
            Assert.AreEqual(0, probe.Count);
            ticks.Step(1.1f);
            Assert.AreEqual(1, probe.Count);
            Assert.AreEqual(1, CombatScheduler.Count);
        }

        [Test]
        public void Schedule_AfterCancellingTheNextOne_TheRestStayOnTime()
        {
            var ticks = new ManualTickSource();
            CombatServices.TickSource = ticks;
            var probe = new CountingAction();
            int first = CombatScheduler.Schedule(1f, new IAction[] { new CountingAction() }, new ActionContext(null, null));
            CombatScheduler.Schedule(3f, new IAction[] { probe }, new ActionContext(null, null));
            Assert.IsTrue(CombatScheduler.Cancel(first));

            ticks.Step(2.5f);
            Assert.AreEqual(0, probe.Count);
            ticks.Step(1f);
            Assert.AreEqual(1, probe.Count);
        }

        [Test]
        public void Schedule_CancelsOnTheTickTheSourceDies_BeforeAnythingIsDue()
        {
            var ticks = new ManualTickSource();
            CombatServices.TickSource = ticks;
            using var source = new FakeUnit("Source");
            var health = new FakeHealth { Owner = source };
            source.Add(health);
            var watched = new CountingAction();
            var kept = new CountingAction();
            var ctx = new ActionContext(source, null);
            CombatScheduler.Schedule(5f, new IAction[] { watched }, in ctx, cancelIfSourceDies: true);
            CombatScheduler.Schedule(5f, new IAction[] { kept }, in ctx);

            ticks.Step(1f);
            Assert.AreEqual(2, CombatScheduler.Count);
            health.Kill(in ctx);
            ticks.Step(1f);
            Assert.AreEqual(1, CombatScheduler.Count);
            ticks.Step(4f);
            Assert.AreEqual(0, watched.Count);
            Assert.AreEqual(1, kept.Count);
        }
    }
}
