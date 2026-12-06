using System.Collections.Generic;
using NUnit.Framework;
using TimelineUI.View;
using static TimelineUI.Tests.TestSequences;

namespace TimelineUI.Tests
{
    public class ViewLogicTests
    {
        [Test]
        public void TimeAxisRoundTrips()
        {
            var axis = new TimeAxis(100, Seconds(2));
            Assert.That(axis.TimeToPixel(Seconds(3)), Is.EqualTo(100f));
            Assert.That(axis.PixelToTime(50f), Is.EqualTo(Seconds(2.5)));
            Assert.That(axis.PixelsToDuration(-100f), Is.EqualTo(Seconds(-1)));
        }

        [Test]
        public void RulerSpacingFollowsZoom()
        {
            var rate = FrameRate.Fps30;

            var normal = RulerTicks.Choose(new TimeAxis(100, TimeTick.Zero), rate);
            Assert.That(normal.Major, Is.EqualTo(Seconds(1)));
            Assert.That(normal.Minor, Is.EqualTo(TimeConversion.FromFrames(2, rate)));

            var zoomedIn = RulerTicks.Choose(new TimeAxis(3000, TimeTick.Zero), rate);
            Assert.That(zoomedIn.Major, Is.EqualTo(TimeConversion.FromFrames(1, rate)));

            var zoomedOut = RulerTicks.Choose(new TimeAxis(5, TimeTick.Zero), rate);
            Assert.That(zoomedOut.Major, Is.EqualTo(Seconds(15)));
        }

        [Test]
        public void RulerEnumeratesMultiplesInRange()
        {
            var ticks = new List<TimeTick>();
            RulerTicks.Enumerate(Seconds(0.5), Seconds(3), Seconds(1), ticks);
            Assert.That(ticks, Is.EqualTo(new[] { Seconds(0), Seconds(1), Seconds(2), Seconds(3) }));
        }

        [Test]
        public void SnapsToTheNearestTargetWithinThreshold()
        {
            var axis = new TimeAxis(100, TimeTick.Zero); // 1 px = 10 ms
            var targets = new List<TimeTick> { Seconds(1), Seconds(2), Seconds(5) };
            var moving = new[] { Seconds(0), Seconds(1.5) }; // a clip [0, 1.5)

            // Raw delta 0.96s: the start lands at 0.96 (4 px from 1s), the end at 2.46 (46 px from 2s).
            Assert.That(Snapper.TrySnapDelta(Seconds(0.96), moving, targets, axis, 8, out var delta, out var target), Is.True);
            Assert.That(delta, Is.EqualTo(Seconds(1)));
            Assert.That(target, Is.EqualTo(Seconds(1)));

            // Raw delta 0.47s: the end lands at 1.97 (3 px from 2s) and wins over the start (53 px from 1s).
            Assert.That(Snapper.TrySnapDelta(Seconds(0.47), moving, targets, axis, 8, out delta, out target), Is.True);
            Assert.That(delta, Is.EqualTo(Seconds(0.5)));
            Assert.That(target, Is.EqualTo(Seconds(2)));

            Assert.That(Snapper.TrySnapDelta(Seconds(3.2), moving, targets, axis, 8, out _, out _), Is.False);
        }

        [Test]
        public void ViewStateReportsOnlyRealChanges()
        {
            var state = new TimelineViewState();
            var aspects = new List<ViewStateAspects>();
            state.Changed += aspects.Add;

            state.Playhead = Seconds(1);
            state.Playhead = Seconds(1);
            state.SetSelection(new[] { "a", "b" });
            state.SetSelection(new[] { "b", "a" });
            state.SetAxis(200, Seconds(-1));

            Assert.That(aspects, Is.EqualTo(new[] { ViewStateAspects.Playhead, ViewStateAspects.Selection, ViewStateAspects.Axis }));
            Assert.That(state.ScrollTime, Is.EqualTo(TimeTick.Zero), "scroll time is clamped at zero");
        }
    }
}
