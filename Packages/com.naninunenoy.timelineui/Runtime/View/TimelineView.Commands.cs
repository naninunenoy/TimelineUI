using System;
using System.Linq;
using TimelineUI.Editing;
using TimelineUI.Model;

namespace TimelineUI.View
{
    // What the UI can ask for. Keyboard shortcuts call these too; hosts may call them from their own buttons.
    public sealed partial class TimelineView
    {
        public void ScrubTo(TimeTick time) => PlayheadScrubbed?.Invoke(TimeTick.Max(TimeTick.Zero, time));

        public void StepFrames(int frames)
        {
            var frame = TimeConversion.ToNearestFrame(ViewState.Playhead, FrameRate) + frames;
            ScrubTo(TimeConversion.FromFrames(Math.Max(0, frame), FrameRate));
        }

        public void TogglePlay()
        {
            if (ViewState.IsPlaying) PauseRequested?.Invoke();
            else PlayRequested?.Invoke();
        }

        public void RequestUndo() => UndoRequested?.Invoke();

        public void RequestRedo() => RedoRequested?.Invoke();

        /// <summary>Sets the loop range from two times in either order and turns looping on.</summary>
        public void SetLoopRange(TimeTick a, TimeTick b)
        {
            ViewState.LoopRange = TimeRange.FromUnordered(a, b);
            ViewState.LoopEnabled = true;
        }

        public void SetLoopStartAtPlayhead()
        {
            var end = ViewState.LoopRange?.End ?? Sequence?.Duration ?? ViewState.Playhead;
            SetLoopRange(ViewState.Playhead, end);
        }

        public void SetLoopEndAtPlayhead()
        {
            var start = ViewState.LoopRange?.Start ?? TimeTick.Zero;
            SetLoopRange(start, ViewState.Playhead);
        }

        public void SelectAll()
        {
            var sequence = Sequence;
            if (sequence == null) return;
            SetSelection(sequence.Tracks.SelectMany(t => t.Items).Select(i => i.Id));
        }

        public void ClearSelection() => SetSelection(null);

        public void CopySelection()
        {
            if (Sequence == null || ViewState.SelectedIds.Count == 0) return;
            Clipboard = ClipboardContent.Copy(Sequence, ViewState.SelectedIds);
        }

        public void CutSelection()
        {
            CopySelection();
            DeleteSelection();
        }

        /// <summary>Pastes onto the original tracks so that the earliest item lands on the playhead.</summary>
        public void PasteAtPlayhead()
        {
            if (Clipboard == null || Clipboard.IsEmpty) return;
            var operation = new PasteItems(Clipboard, ViewState.Playhead);
            EditCommitted?.Invoke(operation);
            SelectExisting(operation.NewIds.ToArray());
        }

        public void DeleteSelection()
        {
            if (ViewState.SelectedIds.Count == 0) return;
            EditCommitted?.Invoke(new DeleteItems(ViewState.SelectedIds.ToArray()));
        }

        /// <summary>Moves <paramref name="time"/> to the nearest frame if frame snapping is on.</summary>
        public TimeTick SnapToFrame(TimeTick time)
        {
            var snap = ViewState.Snap;
            return snap.Enabled && snap.ToFrames ? TimeConversion.SnapToFrame(time, FrameRate) : time;
        }

        /// <summary>Selects the ids that exist in the model (edits may have been rejected).</summary>
        void SelectExisting(string[] ids)
        {
            var sequence = Sequence;
            if (sequence == null) return;
            SetSelection(ids.Where(id => sequence.TryFindItem(id, out _, out ITrackItem _)));
        }
    }
}
