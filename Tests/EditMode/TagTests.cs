using System.Collections.Generic;
using NUnit.Framework;

namespace CG.CombatFramework.Tests
{
    public class TagTests
    {
        private TestAssets assets;
        private FakeUnit unit;
        private readonly List<TagAddedEvent> added = new();
        private readonly List<TagRemovedEvent> removed = new();
        private GameEventHandler<TagAddedEvent> onAdded;
        private GameEventHandler<TagRemovedEvent> onRemoved;
        private GameEventHandler<TagAddedEvent> onGlobalAdded;
        private int globalAdded;

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            unit = new FakeUnit("Tagged");
            added.Clear();
            removed.Clear();
            globalAdded = 0;
            onAdded = (in TagAddedEvent e) => added.Add(e);
            onRemoved = (in TagRemovedEvent e) => removed.Add(e);
            onGlobalAdded = (in TagAddedEvent e) => globalAdded++;
            unit.Events.Subscribe(onAdded);
            unit.Events.Subscribe(onRemoved);
            CombatServices.Events.Subscribe(onGlobalAdded);
        }

        [TearDown]
        public void TearDown()
        {
            CombatServices.Events.Unsubscribe(onGlobalAdded);
            unit.Dispose();
            assets.Dispose();
        }

        [Test]
        public void Tags_AreReferenceCounted()
        {
            var tags = new TagContainer(null);
            var stunned = assets.Tag("State.Stunned");
            tags.Add(stunned);
            tags.Add(stunned);
            tags.Remove(stunned);
            Assert.IsTrue(tags.HasExact(stunned));
            tags.Remove(stunned);
            Assert.IsFalse(tags.HasExact(stunned));
        }

        [Test]
        public void Has_MatchesChildTags()
        {
            var state = assets.Tag("State");
            var tags = new TagContainer(null);
            tags.Add(assets.Tag("State.Stunned", state));
            Assert.IsTrue(tags.Has(state));
        }

        [Test]
        public void Owned_RaisesOnFirstAddAndLastRemove_OnBothBuses()
        {
            var stunned = assets.Tag("State.Stunned");
            unit.Tags.Add(stunned);
            unit.Tags.Add(stunned);
            Assert.AreEqual(1, added.Count);
            Assert.AreEqual(1, globalAdded);
            Assert.AreSame(unit, added[0].Unit);
            Assert.AreSame(stunned, added[0].Tag);

            unit.Tags.Remove(stunned);
            Assert.AreEqual(0, removed.Count, "one holder is left");
            unit.Tags.Remove(stunned);
            Assert.AreEqual(1, removed.Count);
            Assert.AreSame(stunned, removed[0].Tag);
        }

        [Test]
        public void Clear_RaisesOneRemovalPerTag()
        {
            var stunned = assets.Tag("State.Stunned");
            var burning = assets.Tag("State.Burning");
            unit.Tags.Add(stunned);
            unit.Tags.Add(burning);
            unit.Tags.Add(burning);

            unit.Tags.Clear();

            Assert.AreEqual(2, removed.Count);
            Assert.IsFalse(unit.Tags.HasExact(stunned));
            Assert.IsFalse(unit.Tags.HasExact(burning));
        }

        [Test]
        public void Clear_LetsHandlersChangeTags()
        {
            var stunned = assets.Tag("State.Stunned");
            var dazed = assets.Tag("State.Dazed");
            unit.Tags.Add(stunned);
            GameEventHandler<TagRemovedEvent> daze = (in TagRemovedEvent e) => unit.Tags.Add(dazed);
            unit.Events.Subscribe(daze);

            Assert.DoesNotThrow(() => unit.Tags.Clear());
            unit.Events.Unsubscribe(daze);
            Assert.IsTrue(unit.Tags.HasExact(dazed));
            Assert.IsFalse(unit.Tags.HasExact(stunned));
        }

        [Test]
        public void Has_KeepsASharedParent_UntilItsLastChildLeaves()
        {
            var state = assets.Tag("State");
            var stunned = assets.Tag("State.Stunned", state);
            var rooted = assets.Tag("State.Rooted", state);
            var tags = new TagContainer(null);
            tags.Add(stunned);
            tags.Add(rooted);
            tags.Remove(stunned);
            Assert.IsTrue(tags.Has(state));
            Assert.IsFalse(tags.HasExact(state));
            tags.Remove(rooted);
            Assert.IsFalse(tags.Has(state));
        }

        [Test]
        public void Reparenting_WhileHeld_LeavesNothingBehind()
        {
            var oldRoot = assets.Tag("Old");
            var newRoot = assets.Tag("New");
            var child = assets.Tag("Child", oldRoot);
            var tags = new TagContainer(null);
            tags.Add(child);

            child.Parent = newRoot;
            Assert.IsTrue(child.IsOrDescendedFrom(newRoot));
            Assert.IsFalse(child.IsOrDescendedFrom(oldRoot));
            tags.Remove(child);
            Assert.IsFalse(tags.Has(oldRoot));
            Assert.IsFalse(tags.Has(newRoot));

            tags.Add(child);
            Assert.IsTrue(tags.Has(newRoot));
            Assert.IsFalse(tags.Has(oldRoot));
        }

        [Test]
        public void Has_SurvivesAParentLoop()
        {
            var a = assets.Tag("A");
            var b = assets.Tag("B", a);
            a.Parent = b;
            var tags = new TagContainer(null);
            tags.Add(a);
            Assert.IsTrue(tags.Has(b));
            tags.Remove(a);
            Assert.IsFalse(tags.Has(b));
        }

        [Test]
        public void Unowned_RaisesNothing()
        {
            var tags = new TagContainer(null);
            tags.Add(assets.Tag("State.Stunned"));
            Assert.AreEqual(0, globalAdded);
        }

        [Test]
        public void Has_CountsEveryChild_AndClearForgetsThemAll()
        {
            var root = assets.Tag("Root");
            var first = assets.Tag("First", root);
            var second = assets.Tag("Second", root);
            var tags = new TagContainer(null);
            tags.Add(first);
            tags.Add(second);
            Assert.IsFalse(tags.Has(assets.Tag("Made Later")));
            tags.Remove(first);
            Assert.IsTrue(tags.Has(root));
            tags.Clear();
            Assert.IsFalse(tags.Has(root));
            Assert.IsFalse(tags.Has(second));
            tags.Add(second);
            tags.Remove(second);
            Assert.IsFalse(tags.Has(root));
        }
    }
}
