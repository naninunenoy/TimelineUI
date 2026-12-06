using System.Collections.Generic;
using NUnit.Framework;
using TimelineUI.Editing;
using TimelineUI.Model;
using TimelineUI.Playback;
using static TimelineUI.Tests.TestSequences;

namespace TimelineUI.Tests
{
    public class TimelinePlayerTests
    {
        TimelineController controller;
        TimelinePlayer player;
        List<string> fired;
        List<bool> playing;

        [SetUp]
        public void SetUp()
        {
            var sequence = Full();
            sequence.Duration = Seconds(4);
            controller = new TimelineController(sequence);
            player = new TimelinePlayer(controller);
            fired = new List<string>();
            playing = new List<bool>();
            player.MarkerFired += (track, marker) => fired.Add(marker.EventName);
            player.PlayingChanged += playing.Add;
        }

        [TearDown]
        public void TearDown() => player.Dispose();

        [Test]
        public void PlaysAndFiresMarkersOnceInOrder()
        {
            var times = new List<TimeTick>();
            player.TimeChanged += times.Add;

            player.Play();
            player.Update(1.0);
            player.Update(1.0);

            Assert.That(player.Time, Is.EqualTo(Seconds(2)));
            Assert.That(times, Is.EqualTo(new[] { Seconds(1), Seconds(2) }));
            Assert.That(fired, Is.EqualTo(new[] { "A", "B" }));
        }

        [Test]
        public void FiresMarkersAtTheStartTime()
        {
            player.Seek(Seconds(0.5));
            player.Play();
            player.Update(0.1);

            Assert.That(fired, Is.EqualTo(new[] { "A" }));
        }

        [Test]
        public void StopsAtTheEnd()
        {
            player.Play();
            player.Update(10);

            Assert.That(player.Time, Is.EqualTo(Seconds(4)));
            Assert.That(playing, Is.EqualTo(new[] { true, false }));

            player.Play();
            Assert.That(player.Time, Is.EqualTo(TimeTick.Zero), "playing at the end restarts from zero");
        }

        [Test]
        public void LoopsWithinTheRange()
        {
            player.LoopRange = new TimeRange(Seconds(1), Seconds(2));

            player.Play();
            Assert.That(player.Time, Is.EqualTo(Seconds(1)), "play starts at the loop start");
            player.Update(1.75); // 1 -> 2.75 wraps to 1.75, passing B (1.5s) twice

            Assert.That(player.Time, Is.EqualTo(Seconds(1.75)));
            Assert.That(fired, Is.EqualTo(new[] { "B", "B" }));
        }

        [Test]
        public void ScrubbingDoesNotFireMarkersByDefault()
        {
            player.Seek(Seconds(3));
            Assert.That(fired, Is.Empty);

            player.FireMarkersWhileScrubbing = true;
            player.Seek(Seconds(0));
            player.Seek(Seconds(1));
            Assert.That(fired, Is.EqualTo(new[] { "A" }));
        }

        [Test]
        public void SeekIsClampedToTheSequence()
        {
            player.Seek(Seconds(99));
            Assert.That(player.Time, Is.EqualTo(Seconds(4)));
            player.Seek(Seconds(-1));
            Assert.That(player.Time, Is.EqualTo(TimeTick.Zero));
        }
    }
}
