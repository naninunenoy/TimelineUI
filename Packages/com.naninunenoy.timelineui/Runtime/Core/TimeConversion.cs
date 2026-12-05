using System;

namespace TimelineUI
{
    /// <summary>
    /// The single place that converts between <see cref="TimeTick"/> and seconds.
    /// Do not convert time on your own elsewhere.
    /// </summary>
    public static class TimeConversion
    {
        /// <summary>
        /// Ticks per second (the "flick" unit). Divisible by 24, 25, 30, 48, 50, 60, 90, 100, 120,
        /// so frames of common frame rates land on exact ticks.
        /// </summary>
        public const long TicksPerSecond = 705_600_000;

        public static double ToSeconds(TimeTick time) => (double)time.Value / TicksPerSecond;

        public static TimeTick FromSeconds(double seconds) =>
            new TimeTick((long)Math.Round(seconds * TicksPerSecond, MidpointRounding.AwayFromZero));
    }
}
