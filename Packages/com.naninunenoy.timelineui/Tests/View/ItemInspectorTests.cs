using System.Collections.Generic;
using NUnit.Framework;
using TimelineUI.Editing;
using TimelineUI.Model;
using TimelineUI.View;
using UnityEngine;

namespace TimelineUI.Tests
{
    public class ItemInspectorTests
    {
        static SetItemField Speed(float value) => new SetItemField("clip", "Speed", value);

        FieldEditSession session;
        List<string> log;

        [SetUp]
        public void SetUp()
        {
            session = new FieldEditSession();
            log = new List<string>();
            session.Began += o => log.Add($"Begin {((SetItemField)o).Value}");
            session.Updated += o => log.Add($"Update {((SetItemField)o).Value}");
            session.Committed += o => log.Add($"Commit {((SetItemField)o).Value}");
            session.Canceled += o => log.Add($"Cancel {((SetItemField)o).Value}");
        }

        [Test]
        public void ChangesWhileThePointerIsDownAreOneEdit()
        {
            session.PointerDown();
            session.ValueChanged(Speed(1));
            session.ValueChanged(Speed(2));
            session.ValueChanged(Speed(3));
            session.PointerUp();

            Assert.That(log, Is.EqualTo(new[] { "Begin 1", "Update 2", "Update 3", "Commit 3" }));
        }

        [Test]
        public void OtherChangesAreCommittedAtOnce()
        {
            session.ValueChanged(Speed(1));
            session.PointerDown();
            session.PointerUp();
            session.ValueChanged(Speed(2));

            Assert.That(log, Is.EqualTo(new[] { "Commit 1", "Commit 2" }));
        }

        [Test]
        public void CancelIgnoresTheRestOfTheDrag()
        {
            session.PointerDown();
            session.ValueChanged(Speed(1));
            session.Cancel();
            session.ValueChanged(Speed(2));
            session.PointerUp();

            Assert.That(log, Is.EqualTo(new[] { "Begin 1", "Cancel 1" }));
            Assert.That(session.IsEditing, Is.False);
        }

        [Test]
        public void DefaultRegistryKnowsCommonTypes()
        {
            var registry = FieldEditorRegistry.CreateDefault();

            foreach (var type in new[] { typeof(float), typeof(int), typeof(bool), typeof(string), typeof(TimeTick), typeof(Color), typeof(Vector3), typeof(KeyInterpolation) })
            {
                Assert.That(registry.CanEdit(type), Is.True, type.Name);
            }
            Assert.That(registry.CanEdit(typeof(List<int>)), Is.False);
        }
    }
}
