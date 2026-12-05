using System.Text;
using TimelineUI.Editing;
using TimelineUI.Evaluation;
using TimelineUI.Model;
using TimelineUI.View;
using UnityEngine;
using UnityEngine.UIElements;

namespace TimelineUI.Sandbox
{
    /// <summary>
    /// Wires Model / ViewState / Evaluator / Controller / View together for manual testing.
    /// Drag the clip, then undo with Ctrl+Z (redo with Ctrl+Y / Ctrl+Shift+Z) or the buttons.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class TimelineSandbox : MonoBehaviour
    {
        sealed class StatusClipEvaluator : IClipEvaluator
        {
            public readonly StringBuilder Text = new StringBuilder();

            public void Evaluate(ClipTrack track, Clip clip, TimeTick localTime)
            {
                Text.Append($"{clip.Name} ({TimeConversion.ToSeconds(localTime):0.00}s)  ");
            }
        }

        TimelineController controller;
        TimelineViewState viewState;
        TimelineView view;
        SequenceEvaluator evaluator;
        StatusClipEvaluator status;
        Button undoButton;
        Button redoButton;
        Label statusLabel;

        void OnEnable()
        {
            var sequence = new Sequence { Duration = TimeConversion.FromSeconds(10) };
            var track = new ClipTrack { Name = "Track 1" };
            track.Clips.Add(new Clip
            {
                Name = "Clip A",
                Start = TimeConversion.FromSeconds(1),
                Length = TimeConversion.FromSeconds(2),
            });
            sequence.Tracks.Add(track);

            controller = new TimelineController(sequence);
            viewState = new TimelineViewState { PixelsPerSecond = 100, Playhead = TimeConversion.FromSeconds(2.5) };
            status = new StatusClipEvaluator();
            evaluator = new SequenceEvaluator(status);

            view = new TimelineView(viewState);
            view.SetModelSource(controller);
            controller.Attach(view);
            controller.Changed += OnModelChanged;
            controller.HistoryChanged += RefreshButtons;

            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.Add(CreateToolbar());
            root.Add(view);

            RefreshButtons();
            Evaluate();
            view.Focus();
        }

        void OnDisable()
        {
            if (controller == null) return;
            controller.Detach(view);
            controller.Changed -= OnModelChanged;
            controller.HistoryChanged -= RefreshButtons;
            view.SetModelSource(null);
            view.RemoveFromHierarchy();
            controller = null;
        }

        VisualElement CreateToolbar()
        {
            var toolbar = new VisualElement();
            toolbar.style.flexDirection = FlexDirection.Row;
            toolbar.style.alignItems = Align.Center;
            toolbar.style.paddingLeft = 4;
            toolbar.style.paddingTop = 4;
            toolbar.style.paddingBottom = 4;
            toolbar.style.backgroundColor = new Color(0.22f, 0.22f, 0.22f);

            undoButton = new Button(() => controller.Undo()) { text = "Undo" };
            redoButton = new Button(() => controller.Redo()) { text = "Redo" };
            statusLabel = new Label();
            statusLabel.style.color = Color.white;
            statusLabel.style.marginLeft = 12;

            toolbar.Add(undoButton);
            toolbar.Add(redoButton);
            toolbar.Add(statusLabel);
            return toolbar;
        }

        void OnModelChanged(ModelChange change) => Evaluate();

        void RefreshButtons()
        {
            undoButton.SetEnabled(controller.CanUndo);
            redoButton.SetEnabled(controller.CanRedo);
        }

        void Evaluate()
        {
            status.Text.Clear();
            evaluator.Evaluate(controller.Current, viewState.Playhead);
            var active = status.Text.Length > 0 ? status.Text.ToString() : "(none)";
            statusLabel.text = $"Playhead {TimeConversion.ToSeconds(viewState.Playhead):0.00}s  Active: {active}";
        }
    }
}
