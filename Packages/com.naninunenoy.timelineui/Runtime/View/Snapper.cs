using System;
using System.Collections.Generic;

namespace TimelineUI.View
{
    /// <summary>Snapping on top of <see cref="TimeAxis"/>: the threshold is in pixels, so it follows the zoom.</summary>
    public static class Snapper
    {
        /// <summary>
        /// Finds the target nearest to any of <paramref name="movingPoints"/> moved by <paramref name="rawDelta"/>.
        /// </summary>
        /// <param name="sortedTargets">Snap targets in ascending order.</param>
        /// <param name="snappedDelta">The delta that puts the nearest moving point exactly on the target.</param>
        /// <returns>False if no target is within <paramref name="thresholdPixels"/>.</returns>
        public static bool TrySnapDelta(
            TimeTick rawDelta,
            IReadOnlyList<TimeTick> movingPoints,
            IReadOnlyList<TimeTick> sortedTargets,
            TimeAxis axis,
            float thresholdPixels,
            out TimeTick snappedDelta,
            out TimeTick target)
        {
            snappedDelta = rawDelta;
            target = default;
            var found = false;
            var bestPixels = thresholdPixels;
            if (sortedTargets.Count == 0) return false;

            foreach (var point in movingPoints)
            {
                var moved = point + rawDelta;
                var index = LowerBound(sortedTargets, moved);
                for (var i = index - 1; i <= index; i++)
                {
                    if (i < 0 || i >= sortedTargets.Count) continue;
                    var candidate = sortedTargets[i];
                    var pixels = Math.Abs(axis.DurationToPixels(candidate - moved));
                    if (pixels > bestPixels || (found && pixels >= bestPixels)) continue;
                    found = true;
                    bestPixels = pixels;
                    target = candidate;
                    snappedDelta = rawDelta + (candidate - moved);
                }
            }
            return found;
        }

        public static bool TrySnapTime(TimeTick time, IReadOnlyList<TimeTick> sortedTargets, TimeAxis axis, float thresholdPixels, out TimeTick snapped)
        {
            var found = TrySnapDelta(TimeTick.Zero, new[] { time }, sortedTargets, axis, thresholdPixels, out var delta, out _);
            snapped = time + delta;
            return found;
        }

        /// <summary>The first index whose value is not less than <paramref name="value"/>.</summary>
        static int LowerBound(IReadOnlyList<TimeTick> sorted, TimeTick value)
        {
            int low = 0, high = sorted.Count;
            while (low < high)
            {
                var mid = (low + high) / 2;
                if (sorted[mid] < value) low = mid + 1;
                else high = mid;
            }
            return low;
        }
    }
}
