using System.Collections.Generic;
using NUnit.Framework;
using TimelineUI.Editing;
using TimelineUI.Evaluation;
using TimelineUI.Model;
using TimelineUI.Playback;
using TimelineUI.View;
using static TimelineUI.Tests.TestSequences;

namespace TimelineUI.Tests
{
    public class TimelinePlayerTests
    {
        TimelineViewState state;
        TimelinePlayer player;
        List<string> fired;

        [SetUp]
        public void SetUp()
        {
            var sequence = Full();
            sequence.Duration = Seconds(4);
            state = new TimelineViewState();
            player = new TimelinePlayer(new TimelineController(sequence), state, new SequenceEvaluator());
            fired = new List<string>();
            player.MarkerFired += (track, marker) => fired.Add(marker.EventName);
        }

        [Test]
        public void PlaysAndFiresMarkersOnceInOrder()
        {
            player.Play();
            player.Update(1.0);
            player.Update(1.0);

            Assert.That(state.Playhead, Is.EqualTo(Seconds(2)));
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

            Assert.That(state.Playhead, Is.EqualTo(Seconds(4)));
            Assert.That(player.IsPlaying, Is.False);

            player.Play();
            Assert.That(state.Playhead, Is.EqualTo(TimeTick.Zero), "playing at the end restarts from zero");
        }

        [Test]
        public void LoopsWithinTheRange()
        {
            state.LoopRange = new TimeRange(Seconds(1), Seconds(2));
            state.LoopEnabled = true;

            player.Play();
            Assert.That(state.Playhead, Is.EqualTo(Seconds(1)), "play starts at the loop start");
            player.Update(1.75); // 1 -> 2.75 wraps to 1.75, passing B (1.5s) twice

            Assert.That(state.Playhead, Is.EqualTo(Seconds(1.75)));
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
    }
}
