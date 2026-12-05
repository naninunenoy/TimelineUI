using System;
using System.Globalization;

namespace TimelineUI
{
    /// <summary>
    /// The single place that converts between <see cref="TimeTick"/> and seconds, frames and display text.
    /// Do not convert time on your own elsewhere. Pixels are handled by <see cref="View.TimeAxis"/>.
    /// </summary>
    public static class TimeConversion
    {
        /// <summary>
        /// Ticks per second (the "flick" unit). Divisible by 24, 25, 30, 48, 50, 60, 90, 100, 120,
        /// so frames of common frame rates land on exact ticks (29.97 fps too).
        /// </summary>
        public const long TicksPerSecond = 705_600_000;

        public static double ToSeconds(TimeTick time) => (double)time.Value / TicksPerSecond;

        public static TimeTick FromSeconds(double seconds) =>
            new TimeTick((long)Math.Round(seconds * TicksPerSecond, MidpointRounding.AwayFromZero));

        /// <summary>The start time of frame <paramref name="frame"/>.</summary>
        public static TimeTick FromFrames(long frame, FrameRate rate)
        {
            Validate(rate);
            return new TimeTick(MulDiv(frame, TicksPerSecond * rate.Denominator, rate.Numerator, MidpointRounding.ToEven, floor: true));
        }

        /// <summary>The frame that contains <paramref name="time"/> (rounded toward negative infinity).</summary>
        public static long ToFrames(TimeTick time, FrameRate rate)
        {
            Validate(rate);
            return MulDiv(time.Value, rate.Numerator, TicksPerSecond * rate.Denominator, MidpointRounding.ToEven, floor: true);
        }

        /// <summary>The frame whose start is nearest to <paramref name="time"/>.</summary>
        public static long ToNearestFrame(TimeTick time, FrameRate rate)
        {
            Validate(rate);
            return MulDiv(time.Value, rate.Numerator, TicksPerSecond * rate.Denominator, MidpointRounding.AwayFromZero, floor: false);
        }

        /// <summary>Moves <paramref name="time"/> to the nearest frame start.</summary>
        public static TimeTick SnapToFrame(TimeTick time, FrameRate rate) => FromFrames(ToNearestFrame(time, rate), rate);

        /// <summary>HH:MM:SS:FF, non-drop-frame, with the frame rate rounded to an integer.</summary>
        public static string FormatTimecode(TimeTick time, FrameRate rate)
        {
            var frames = ToFrames(time, rate);
            var sign = frames < 0 ? "-" : "";
            frames = Math.Abs(frames);
            var fps = Math.Max(1, (long)Math.Round(rate.FramesPerSecond));
            var ff = frames % fps;
            var totalSeconds = frames / fps;
            var ss = totalSeconds % 60;
            var mm = totalSeconds / 60 % 60;
            var hh = totalSeconds / 3600;
            return string.Format(CultureInfo.InvariantCulture, "{0}{1:00}:{2:00}:{3:00}:{4:00}", sign, hh, mm, ss, ff);
        }

        public static string Format(TimeTick time, FrameRate rate, TimeDisplayMode mode)
        {
            switch (mode)
            {
                case TimeDisplayMode.Frames:
                    return ToFrames(time, rate).ToString(CultureInfo.InvariantCulture);
                case TimeDisplayMode.Seconds:
                    return ToSeconds(time).ToString("0.00", CultureInfo.InvariantCulture) + "s";
                default:
                    return FormatTimecode(time, rate);
            }
        }

        static void Validate(FrameRate rate)
        {
            if (!rate.IsValid) throw new ArgumentException("Invalid frame rate.", nameof(rate));
        }

        // a * b / c without overflowing long in the intermediate product.
        static long MulDiv(long a, long b, long c, MidpointRounding rounding, bool floor)
        {
            var value = (decimal)a * b / c;
            return (long)(floor ? decimal.Floor(value) : decimal.Round(value, rounding));
        }
    }
}
