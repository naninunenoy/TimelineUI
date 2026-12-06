using System.Collections.Generic;
using NUnit.Framework;
using TimelineUI.Editing;
using TimelineUI.Model;
using TimelineUI.Playback;
using static TimelineUI.Tests.TestSequences;

namespace TimelineUI.Tests
{
    public class LoggedClip : Clip
    {
    }

    /// <summary>Records every callback as "Kind:ClipName@seconds".</summary>
    public class LoggingBehaviour : ClipBehaviour<LoggedClip>
    {
        public static readonly List<string> Log = new List<string>();

        void Write(string kind, ClipContext context) =>
            Log.Add($"{kind}:{Clip.Name}@{TimeConversion.ToSeconds(context.LocalTime):0.00}");

        protected override void OnCreate() => Log.Add($"Create:{Clip.Name}");
        protected override void OnEnter(ClipContext context) => Write("Enter", context);
        protected override void Evaluate(ClipContext context) => Write("Eval", context);
        protected override void OnExit(ClipContext context) => Write("Exit", context);
        protected override void OnDestroy() => Log.Add($"Destroy:{Clip.Name}");
    }

    public class SequenceEvaluatorTests
    {
        sealed class Properties : IPropertyApplier
        {
            public readonly List<string> Log = new List<string>();
            public void Apply(PropertyTrack track, float value, object binding) => Log.Add($"{track.Id}={value:0.00} on {binding}");
        }

        Sequence sequence;
        ClipTrack track;
        SequenceEvaluator evaluator;
        static List<string> Log => LoggingBehaviour.Log;

        [SetUp]
        public void SetUp()
        {
            Log.Clear();
            sequence = new Sequence { Duration = Seconds(10) };
            track = new ClipTrack("clips");
            track.Clips.Add(new LoggedClip { Name = "A", Start = Seconds(1), Length = Seconds(2) });   // [1, 3)
            track.Clips.Add(new LoggedClip { Name = "B", Start = Seconds(2), Length = Seconds(2) });   // [2, 4)
            track.Clips.Add(new LoggedClip { Name = "S", Start = Seconds(5), Length = Seconds(0.1) }); // [5, 5.1)
            sequence.Tracks.Add(track);
            var registry = new ClipBehaviourRegistry();
            registry.Register<LoggedClip, LoggingBehaviour>();
            evaluator = new SequenceEvaluator(registry);
        }

        [Test]
        public void EntersEvaluatesAndExitsAsTheTimeMoves()
        {
            evaluator.Evaluate(sequence, Seconds(1.5));
            evaluator.Evaluate(sequence, Seconds(2.5));
            evaluator.Evaluate(sequence, Seconds(3.5));

            Assert.That(Log, Is.EqualTo(new[]
            {
                "Create:A", "Enter:A@0.50", "Eval:A@0.50",
                "Create:B", "Enter:B@0.50", "Eval:A@1.50", "Eval:B@0.50",
                "Exit:A@2.00", "Eval:B@1.50",
            }));
        }

        [Test]
        public void SeekingGivesTheSameActiveClipsWhateverHappenedBefore()
        {
            evaluator.Evaluate(sequence, Seconds(2.5));
            var direct = new List<string>(evaluator.ActiveClipIds);

            foreach (var t in new[] { 9.0, 0.0, 3.5, 1.2, 5.05 }) evaluator.Evaluate(sequence, Seconds(t));
            evaluator.Evaluate(sequence, Seconds(2.5));

            Assert.That(evaluator.ActiveClipIds, Is.EquivalentTo(direct));
        }

        [Test]
        public void SeekJumpsOverClipsButPlaybackDoesNot()
        {
            evaluator.Evaluate(sequence, Seconds(4.5));
            Log.Clear();
            evaluator.Evaluate(sequence, Seconds(6));
            Assert.That(Log, Is.Empty, "a seek skips the short clip");

            evaluator.Evaluate(sequence, Seconds(4.5));
            evaluator.Advance(sequence, Seconds(4.5), Seconds(6));
            Assert.That(Log, Is.EqualTo(new[] { "Create:S", "Enter:S@0.00", "Exit:S@0.10" }));
        }

        [Test]
        public void RemovingAnActiveClipExitsAndDestroysIt()
        {
            var controller = new TimelineController(sequence);
            evaluator.Evaluate(sequence, Seconds(1.5));
            var a = track.Clips[0];
            Log.Clear();

            controller.Execute(new DeleteItems(new[] { a.Id }));
            evaluator.Evaluate(sequence, Seconds(1.5));

            Assert.That(Log, Is.EqualTo(new[] { "Exit:A@0.50", "Destroy:A" }));
        }

        [Test]
        public void MutingExitsAndResetDestroysEverything()
        {
            evaluator.Evaluate(sequence, Seconds(2.5));
            Log.Clear();

            track.Muted = true;
            evaluator.Evaluate(sequence, Seconds(2.5));
            Assert.That(Log, Is.EqualTo(new[] { "Exit:B@0.50", "Exit:A@1.50" }), "reverse order of entering");

            Log.Clear();
            evaluator.Reset();
            Assert.That(Log, Is.EquivalentTo(new[] { "Destroy:A", "Destroy:B" }));
        }

        [Test]
        public void ClipsWithoutABehaviourDoNothing()
        {
            track.Clips.Add(new Clip { Name = "plain", Start = Seconds(1), Length = Seconds(1) });
            Assert.DoesNotThrow(() => evaluator.Evaluate(sequence, Seconds(1.5)));
        }

        [Test]
        public void ExceptionsGoToTheHandlerAndEvaluationContinues()
        {
            var registry = new ClipBehaviourRegistry();
            registry.Register(typeof(LoggedClip), () => new ThrowingBehaviour());
            var errors = new List<System.Exception>();
            var throwing = new SequenceEvaluator(registry) { ExceptionHandler = errors.Add };

            throwing.Evaluate(sequence, Seconds(2.5));

            Assert.That(errors, Has.Count.EqualTo(4), "Enter and Evaluate of A and B");
        }

        // For Clip, not LoggedClip, so that RegistryFindsBehavioursByReflection maps LoggedClip to LoggingBehaviour only.
        sealed class ThrowingBehaviour : ClipBehaviour<Clip>
        {
            protected override void OnEnter(ClipContext context) => throw new System.InvalidOperationException();
            protected override void Evaluate(ClipContext context) => throw new System.InvalidOperationException();
        }

        [Test]
        public void PropertyTracksGetTheSampledValueAndTheirBinding()
        {
            var properties = new Properties();
            var bindings = new BindingTable();
            bindings.Set("cube", "CUBE");
            var full = Full();

            new SequenceEvaluator(null, bindings, properties).Evaluate(full, Seconds(1.5));

            Assert.That(properties.Log, Is.EqualTo(new[] { "property=7.50 on CUBE" }));
        }

        [Test]
        public void RegistryFindsBehavioursByReflection()
        {
            var registry = new ClipBehaviourRegistry();
            var added = registry.RegisterFromAssemblies(new[] { typeof(LoggingBehaviour).Assembly });

            Assert.That(added, Is.GreaterThanOrEqualTo(1));
            Assert.That(registry.IsRegistered(typeof(LoggedClip)), Is.True);
            Assert.That(registry.Create(new LoggedClip()), Is.InstanceOf<LoggingBehaviour>());
        }
    }
}
