using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CG.CombatFramework.Tests
{
    public class CombatTickerTests
    {
        private sealed class Probe : ITickable
        {
            private readonly List<string> log;
            private readonly string name;
            public Action OnTick;
            public int Count;

            public Probe(string name = null, List<string> log = null)
            {
                this.name = name;
                this.log = log;
            }

            public void Tick(float deltaTime)
            {
                Count++;
                log?.Add(name);
                OnTick?.Invoke();
            }
        }

        private CombatTicker ticker;

        [SetUp] public void SetUp() => ticker = new GameObject("Ticker").AddComponent<CombatTicker>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(ticker.gameObject);

        [Test]
        public void Step_TicksInRegistrationOrder_OnceEach()
        {
            var log = new List<string>();
            var a = new Probe("A", log);
            var b = new Probe("B", log);
            var c = new Probe("C", log);
            ticker.Register(a);
            ticker.Register(b);
            ticker.Register(a);
            ticker.Register(c);
            ticker.Register(null);

            ticker.Step(0.1f);
            Assert.AreEqual("A,B,C", string.Join(",", log));

            log.Clear();
            ticker.Unregister(a);
            ticker.Unregister(a);
            ticker.Unregister(null);
            ticker.Register(a);
            ticker.Step(0.1f);
            Assert.AreEqual("B,C,A", string.Join(",", log));
        }

        [Test]
        public void UnregisteredDuringAStep_IsNotTickedLaterInIt()
        {
            var first = new Probe();
            var second = new Probe();
            var third = new Probe();
            first.OnTick = () =>
            {
                ticker.Unregister(first);
                ticker.Unregister(second);
            };
            ticker.Register(first);
            ticker.Register(second);
            ticker.Register(third);

            ticker.Step(0.1f);
            ticker.Step(0.1f);
            Assert.AreEqual(1, first.Count);
            Assert.AreEqual(0, second.Count);
            Assert.AreEqual(2, third.Count);
        }

        [Test]
        public void RegisteredDuringAStep_StartsOnTheNextOne()
        {
            var late = new Probe();
            var first = new Probe();
            first.OnTick = () => ticker.Register(late);
            ticker.Register(first);

            ticker.Step(0.1f);
            Assert.AreEqual(0, late.Count);
            ticker.Step(0.1f);
            Assert.AreEqual(1, late.Count);
        }

        [Test]
        public void ReregisteredDuringAStep_TicksOncePerStep()
        {
            var probe = new Probe();
            probe.OnTick = () =>
            {
                ticker.Unregister(probe);
                ticker.Register(probe);
            };
            ticker.Register(probe);
            for (int i = 0; i < 5; i++) ticker.Step(0.1f);
            Assert.AreEqual(5, probe.Count);
        }

        [Test]
        public void ManyComingAndGoing_KeepsTheRestTicking()
        {
            var probes = new Probe[200];
            var expected = new int[probes.Length];
            var registered = new bool[probes.Length];
            for (int i = 0; i < probes.Length; i++) probes[i] = new Probe();

            var random = new System.Random(3);
            for (int step = 0; step < 100; step++)
            {
                for (int change = 0; change < 40; change++)
                {
                    int i = random.Next(probes.Length);
                    if (registered[i]) ticker.Unregister(probes[i]);
                    else ticker.Register(probes[i]);
                    registered[i] = !registered[i];
                }
                for (int i = 0; i < probes.Length; i++)
                {
                    if (registered[i]) expected[i]++;
                }
                ticker.Step(0.1f);
            }

            for (int i = 0; i < probes.Length; i++) Assert.AreEqual(expected[i], probes[i].Count, $"probe {i}");
        }

        [Test]
        public void Step_DoesNotAllocate()
        {
            for (int i = 0; i < 20; i++) ticker.Register(new Probe());
            ticker.Step(0.1f);
            Assert.That(() => { ticker.Step(0.1f); }, Is.Not.AllocatingGCMemory());
        }
    }
}
