using System.Collections.Generic;

namespace TimelineUI.View
{
    /// <summary>Chooses ruler tick spacing for the zoom level.</summary>
    public static class RulerTicks
    {
        public readonly struct Spacing
        {
            public readonly TimeTick Major;
            public readonly TimeTick Minor;

            public Spacing(TimeTick major, TimeTick minor)
            {
                Major = major;
                Minor = minor;
            }
        }

        static readonly int[] FrameSteps = { 1, 2, 5, 10 };
        static readonly int[] SecondSteps = { 1, 2, 5, 10, 15, 30, 60, 120, 300, 600, 1800, 3600 };

        /// <summary>
        /// Major: the smallest "nice" step at least <paramref name="minMajorPixels"/> wide (frames below one second).
        /// Minor: the smallest step that divides the major one and is at least <paramref name="minMinorPixels"/> wide.
        /// </summary>
        public static Spacing Choose(TimeAxis axis, FrameRate rate, float minMajorPixels = 70f, float minMinorPixels = 6f)
        {
            var candidates = new List<TimeTick>();
            foreach (var frames in FrameSteps)
            {
                if (frames < rate.FramesPerSecond) candidates.Add(TimeConversion.FromFrames(frames, rate));
            }
            foreach (var seconds in SecondSteps) candidates.Add(TimeConversion.FromSeconds(seconds));

            var major = candidates[candidates.Count - 1];
            foreach (var candidate in candidates)
            {
                if (axis.DurationToPixels(candidate) < minMajorPixels) continue;
                major = candidate;
                break;
            }

            var minor = major;
            foreach (var candidate in candidates)
            {
                if (candidate >= major) break;
                if (major.Value % candidate.Value != 0 || axis.DurationToPixels(candidate) < minMinorPixels) continue;
                minor = candidate;
                break;
            }
            return new Spacing(major, minor);
        }

        /// <summary>Fills <paramref name="output"/> with multiples of <paramref name="step"/> in [start, end].</summary>
        public static void Enumerate(TimeTick start, TimeTick end, TimeTick step, List<TimeTick> output)
        {
            output.Clear();
            if (step <= TimeTick.Zero) return;
            var first = FloorDiv(start.Value, step.Value) * step.Value;
            for (var value = first; value <= end.Value; value += step.Value) output.Add(new TimeTick(value));
        }

        static long FloorDiv(long a, long b)
        {
            var q = a / b;
            return (a % b != 0 && (a < 0) != (b < 0)) ? q - 1 : q;
        }
    }
}
