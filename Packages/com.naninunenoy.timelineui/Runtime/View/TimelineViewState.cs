using System;
using System.Collections.Generic;

namespace TimelineUI.View
{
    /// <summary>State of the view only: not saved with the model and not undoable.</summary>
    public sealed class TimelineViewState
    {
        double pixelsPerSecond = 100;
        TimeTick scrollTime;
        TimeTick playhead;

        public double PixelsPerSecond
        {
            get => pixelsPerSecond;
            set
            {
                if (value <= 0 || double.IsNaN(value) || double.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }
                Set(ref pixelsPerSecond, value);
            }
        }

        /// <summary>The time shown at the left edge of the track lanes.</summary>
        public TimeTick ScrollTime
        {
            get => scrollTime;
            set => Set(ref scrollTime, value);
        }

        public TimeTick Playhead
        {
            get => playhead;
            set => Set(ref playhead, value);
        }

        public HashSet<string> SelectedIds { get; } = new HashSet<string>();

        public event Action Changed;

        public TimeAxis Axis => new TimeAxis(pixelsPerSecond, scrollTime);

        /// <summary>Call after changing <see cref="SelectedIds"/>.</summary>
        public void NotifyChanged() => Changed?.Invoke();

        void Set<T>(ref T field, T value) where T : IEquatable<T>
        {
            if (field.Equals(value)) return;
            field = value;
            Changed?.Invoke();
        }
    }
}
