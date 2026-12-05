namespace TimelineUI.View
{
    /// <summary>
    /// Converts between model time and view pixels. This is the boundary between the two:
    /// zoom and snapping are built on top of it, and UI code must not convert on its own.
    /// </summary>
    public readonly struct TimeAxis
    {
        public readonly double PixelsPerSecond;

        /// <summary>The time at pixel 0.</summary>
        public readonly TimeTick Origin;

        public TimeAxis(double pixelsPerSecond, TimeTick origin)
        {
            PixelsPerSecond = pixelsPerSecond;
            Origin = origin;
        }

        public float TimeToPixel(TimeTick time) => DurationToPixels(time - Origin);

        public TimeTick PixelToTime(float pixel) => Origin + PixelsToDuration(pixel);

        public float DurationToPixels(TimeTick duration) =>
            (float)(TimeConversion.ToSeconds(duration) * PixelsPerSecond);

        public TimeTick PixelsToDuration(float pixels) => TimeConversion.FromSeconds(pixels / PixelsPerSecond);
    }
}
