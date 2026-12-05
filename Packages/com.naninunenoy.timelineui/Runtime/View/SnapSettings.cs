namespace TimelineUI.View
{
    public sealed class SnapSettings
    {
        public bool Enabled { get; set; } = true;

        /// <summary>Snap to frame starts when nothing else is within reach.</summary>
        public bool ToFrames { get; set; } = true;

        /// <summary>Snap to clip edges, keyframes and markers.</summary>
        public bool ToItems { get; set; } = true;

        public bool ToPlayhead { get; set; } = true;

        /// <summary>Snap to the loop range edges.</summary>
        public bool ToLoopRange { get; set; } = true;

        /// <summary>How close, in pixels, a target must be to snap to it.</summary>
        public float ThresholdPixels { get; set; } = 8f;
    }
}
