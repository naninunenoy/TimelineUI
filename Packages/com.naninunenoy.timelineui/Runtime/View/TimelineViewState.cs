using System;
using System.Collections.Generic;

namespace TimelineUI.View
{
    [Flags]
    public enum ViewStateAspects
    {
        None = 0,
        /// <summary>Zoom or horizontal scroll.</summary>
        Axis = 1 << 0,
        ScrollY = 1 << 1,
        Playhead = 1 << 2,
        Selection = 1 << 3,
        Loop = 1 << 4,
        Playing = 1 << 5,
        Display = 1 << 6,
        Snap = 1 << 7,
    }

    /// <summary>State of the view only: not saved with the model and not undoable.</summary>
    public sealed class TimelineViewState
    {
        public const double MinPixelsPerSecond = 2;
        public const double MaxPixelsPerSecond = 20000;

        readonly HashSet<string> selectedIds = new HashSet<string>();
        double pixelsPerSecond = 100;
        TimeTick scrollTime;
        float scrollY;
        TimeTick playhead;
        bool isPlaying;
        TimeRange? loopRange;
        bool loopEnabled;
        TimeDisplayMode timeDisplayMode = TimeDisplayMode.Timecode;

        public event Action<ViewStateAspects> Changed;

        public double PixelsPerSecond
        {
            get => pixelsPerSecond;
            set => SetAxis(value, scrollTime);
        }

        /// <summary>The time at the left edge of the track lanes. Never negative.</summary>
        public TimeTick ScrollTime
        {
            get => scrollTime;
            set => SetAxis(pixelsPerSecond, value);
        }

        public TimeAxis Axis => new TimeAxis(pixelsPerSecond, scrollTime);

        public float ScrollY
        {
            get => scrollY;
            set
            {
                value = Math.Max(0, value);
                if (scrollY.Equals(value)) return;
                scrollY = value;
                NotifyChanged(ViewStateAspects.ScrollY);
            }
        }

        public TimeTick Playhead
        {
            get => playhead;
            set
            {
                if (playhead == value) return;
                playhead = value;
                NotifyChanged(ViewStateAspects.Playhead);
            }
        }

        public bool IsPlaying
        {
            get => isPlaying;
            set
            {
                if (isPlaying == value) return;
                isPlaying = value;
                NotifyChanged(ViewStateAspects.Playing);
            }
        }

        /// <summary>The range to loop over. Used only while <see cref="LoopEnabled"/>.</summary>
        public TimeRange? LoopRange
        {
            get => loopRange;
            set
            {
                if (Nullable.Equals(loopRange, value)) return;
                loopRange = value;
                NotifyChanged(ViewStateAspects.Loop);
            }
        }

        public bool LoopEnabled
        {
            get => loopEnabled;
            set
            {
                if (loopEnabled == value) return;
                loopEnabled = value;
                NotifyChanged(ViewStateAspects.Loop);
            }
        }

        public TimeDisplayMode TimeDisplayMode
        {
            get => timeDisplayMode;
            set
            {
                if (timeDisplayMode == value) return;
                timeDisplayMode = value;
                NotifyChanged(ViewStateAspects.Display);
            }
        }

        /// <summary>Call <see cref="NotifyChanged"/> with <see cref="ViewStateAspects.Snap"/> after changing it.</summary>
        public SnapSettings Snap { get; } = new SnapSettings();

        public IReadOnlyCollection<string> SelectedIds => selectedIds;

        public bool IsSelected(string id) => selectedIds.Contains(id);

        /// <summary>Changes zoom and scroll together, with one notification.</summary>
        public void SetAxis(double newPixelsPerSecond, TimeTick newScrollTime)
        {
            if (double.IsNaN(newPixelsPerSecond)) throw new ArgumentOutOfRangeException(nameof(newPixelsPerSecond));
            newPixelsPerSecond = Math.Max(MinPixelsPerSecond, Math.Min(MaxPixelsPerSecond, newPixelsPerSecond));
            newScrollTime = TimeTick.Max(TimeTick.Zero, newScrollTime);
            if (pixelsPerSecond.Equals(newPixelsPerSecond) && scrollTime == newScrollTime) return;
            pixelsPerSecond = newPixelsPerSecond;
            scrollTime = newScrollTime;
            NotifyChanged(ViewStateAspects.Axis);
        }

        /// <summary>Replaces the selection. Returns false if it did not change.</summary>
        public bool SetSelection(IEnumerable<string> ids)
        {
            var next = new HashSet<string>(ids ?? Array.Empty<string>());
            if (next.SetEquals(selectedIds)) return false;
            selectedIds.Clear();
            selectedIds.UnionWith(next);
            NotifyChanged(ViewStateAspects.Selection);
            return true;
        }

        /// <summary>Removes the given ids from the selection. Returns false if none was selected.</summary>
        public bool Deselect(IEnumerable<string> ids)
        {
            var changed = false;
            foreach (var id in ids) changed |= selectedIds.Remove(id);
            if (changed) NotifyChanged(ViewStateAspects.Selection);
            return changed;
        }

        public void NotifyChanged(ViewStateAspects aspects) => Changed?.Invoke(aspects);
    }
}
