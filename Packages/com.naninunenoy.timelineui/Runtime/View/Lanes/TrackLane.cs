using System.Collections.Generic;
using TimelineUI.Editing;
using TimelineUI.Model;
using UnityEngine.UIElements;

namespace TimelineUI.View
{
    /// <summary>
    /// The area of one track where its items are drawn. Only items in the visible time range get elements.
    /// Subclasses decide how an item looks; selection, dragging and virtualization are handled here.
    /// </summary>
    public abstract class TrackLane : VisualElement
    {
        const float VirtualizationMarginPixels = 64f;

        readonly Dictionary<string, TrackItemElement> elements = new Dictionary<string, TrackItemElement>();
        readonly HashSet<string> visibleIds = new HashSet<string>();
        readonly List<string> staleIds = new List<string>();

        public TimelineView View { get; }
        public string TrackId { get; }

        protected TrackLane(TimelineView view, string trackId)
        {
            View = view;
            TrackId = trackId;
            name = "track-lane";
            style.flexGrow = 1;
            style.overflow = Overflow.Hidden;
            RegisterCallback<GeometryChangedEvent>(_ => Sync());
        }

        /// <summary>The track from the current model, looked up by id.</summary>
        public Track Track => View.Sequence?.FindTrack(TrackId);

        /// <summary>Elements of the items that are currently shown.</summary>
        public IReadOnlyDictionary<string, TrackItemElement> Elements => elements;

        /// <summary>Creates, removes and lays out item elements for the items in the visible time range.</summary>
        public void Sync()
        {
            var track = Track;
            var axis = View.ViewState.Axis;
            var width = float.IsNaN(resolvedStyle.width) ? 0f : resolvedStyle.width;
            var visibleStart = axis.PixelToTime(-VirtualizationMarginPixels);
            var visibleEnd = axis.PixelToTime(width + VirtualizationMarginPixels);

            visibleIds.Clear();
            if (track != null)
            {
                foreach (var item in track.Items)
                {
                    if (item.Time > visibleEnd || item.Time + item.Duration < visibleStart) continue;
                    visibleIds.Add(item.Id);
                    if (!elements.TryGetValue(item.Id, out var element))
                    {
                        element = CreateItemElement(item);
                        element.AddManipulator(new ItemDragManipulator(View, element));
                        elements.Add(item.Id, element);
                        Add(element);
                    }
                    LayoutItemElement(element, item, axis);
                    element.SetSelected(View.ViewState.IsSelected(item.Id));
                }
            }

            staleIds.Clear();
            foreach (var id in elements.Keys)
            {
                if (!visibleIds.Contains(id)) staleIds.Add(id);
            }
            foreach (var id in staleIds)
            {
                elements[id].RemoveFromHierarchy();
                elements.Remove(id);
            }
            OnSynced();
        }

        public void RefreshSelection()
        {
            foreach (var pair in elements) pair.Value.SetSelected(View.ViewState.IsSelected(pair.Key));
        }

        /// <summary>Adds the ids of items that overlap [start, end] to <paramref name="result"/>.</summary>
        public void CollectItemsInRange(TimeTick start, TimeTick end, ICollection<string> result)
        {
            var track = Track;
            if (track == null) return;
            foreach (var item in track.Items)
            {
                if (item.Time <= end && item.Time + item.Duration >= start) result.Add(item.Id);
            }
        }

        /// <summary>The operation for a double-click on empty space at <paramref name="time"/>, or null.</summary>
        public virtual EditOperation CreateAddOperation(TimeTick time) => null;

        protected abstract TrackItemElement CreateItemElement(ITrackItem item);

        /// <summary>Positions <paramref name="element"/> (in lane pixels) and updates its content.</summary>
        protected abstract void LayoutItemElement(TrackItemElement element, ITrackItem item, TimeAxis axis);

        /// <summary>Called after each <see cref="Sync"/>, for example to repaint custom drawing.</summary>
        protected virtual void OnSynced()
        {
        }
    }
}
