using System;
using System.IO;
using System.Text;
using TimelineUI.Editing;
using TimelineUI.Evaluation;
using TimelineUI.Model;
using TimelineUI.Playback;
using TimelineUI.Serialization;
using TimelineUI.View;
using UnityEngine;
using UnityEngine.UIElements;

namespace TimelineUI.Sandbox
{
    /// <summary>
    /// Wires Model / ViewState / Evaluator / Controller / Player / View together for manual testing.
    /// A cube is animated by the property track; clips and markers are shown in the status line.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class TimelineSandbox : MonoBehaviour
    {
        const string Help =
            "Drag: move   Click/Shift/Ctrl: select   Drag empty: rubber band   Double-click lane: add   Del: delete   " +
            "Ctrl+C/X/V: copy/cut/paste at playhead   Ctrl+Z/Y: undo/redo   Space: play   ←/→: frame   " +
            "I/O/L: loop in/out/toggle   Shift+drag ruler: loop   Wheel: scroll   Shift+wheel: time   Ctrl+wheel: zoom";

        sealed class SceneBinder : IClipEvaluator, IPropertyApplier
        {
            public readonly StringBuilder ActiveClips = new StringBuilder();
            public Transform Cube;

            public void Evaluate(ClipTrack track, Clip clip, TimeTick localTime)
            {
                ActiveClips.Append($"{clip.Name} ({TimeConversion.ToSeconds(localTime):0.00}s) ");
            }

            public void Apply(PropertyTrack track, float value)
            {
                if (Cube == null || track.BindingId != "cube") return;
                var position = Cube.localPosition;
                switch (track.PropertyPath)
                {
                    case "position.x": position.x = value; break;
                    case "position.y": position.y = value; break;
                }
                Cube.localPosition = position;
            }
        }

        TimelineController controller;
        TimelineViewState viewState;
        TimelineView view;
        TimelinePlayer player;
        SceneBinder binder;
        SequenceSerializer serializer;
        GameObject cube;
        Button playButton;
        Button undoButton;
        Button redoButton;
        Toggle snapToggle;
        Label statusLabel;
        string lastMarker = "-";

        string SavePath => Path.Combine(Application.persistentDataPath, "timelineui-sandbox.json");

        void OnEnable()
        {
            cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Sandbox Cube";

            serializer = new SequenceSerializer();
            controller = new TimelineController(CreateSequence());
            viewState = new TimelineViewState { PixelsPerSecond = 120 };
            binder = new SceneBinder { Cube = cube.transform };
            var evaluator = new SequenceEvaluator()
                .Register(new ClipTrackEvaluator(binder))
                .Register(new PropertyTrackEvaluator(binder));
            player = new TimelinePlayer(controller, viewState, evaluator);

            view = new TimelineView(viewState);
            view.SetModelSource(controller);
            controller.Attach(view);
            player.Attach(view);
            player.MarkerFired += OnMarkerFired;
            controller.HistoryChanged += RefreshButtons;
            viewState.Changed += OnViewStateChanged;

            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            var spacer = new VisualElement { pickingMode = PickingMode.Ignore };
            spacer.style.flexGrow = 1;
            root.Add(spacer);
            root.Add(CreateToolbar());
            view.style.flexGrow = 0;
            view.style.height = 260;
            root.Add(view);

            RefreshButtons();
            player.Evaluate();
            RefreshStatus();
            view.Focus();
        }

        void OnDisable()
        {
            if (controller == null) return;
            controller.Detach(view);
            player.Detach(view);
            player.MarkerFired -= OnMarkerFired;
            controller.HistoryChanged -= RefreshButtons;
            viewState.Changed -= OnViewStateChanged;
            view.SetModelSource(null);
            view.RemoveFromHierarchy();
            if (cube != null) Destroy(cube);
            controller = null;
        }

        void Update()
        {
            player?.Update(Time.deltaTime);
        }

        static Sequence CreateSequence()
        {
            TimeTick S(double seconds) => TimeConversion.FromSeconds(seconds);

            var sequence = new Sequence { Duration = S(10), FrameRate = FrameRate.Fps30 };

            var clips = new ClipTrack { Name = "Clips" };
            clips.Clips.Add(new Clip { Name = "Intro", Start = S(0.5), Length = S(2) });
            clips.Clips.Add(new Clip { Name = "Main", Start = S(3), Length = S(3) });
            sequence.Tracks.Add(clips);

            var x = new PropertyTrack { Name = "Cube X", BindingId = "cube", PropertyPath = "position.x" };
            x.Keys.Add(new Model.Keyframe { Time = S(0), Value = -3 });
            x.Keys.Add(new Model.Keyframe { Time = S(3), Value = 3 });
            x.Keys.Add(new Model.Keyframe { Time = S(6), Value = -3 });
            sequence.Tracks.Add(x);

            var y = new PropertyTrack { Name = "Cube Y", BindingId = "cube", PropertyPath = "position.y" };
            y.Keys.Add(new Model.Keyframe { Time = S(0), Value = 0, Interpolation = KeyInterpolation.Constant });
            y.Keys.Add(new Model.Keyframe { Time = S(4), Value = 1.5f });
            sequence.Tracks.Add(y);

            var markers = new MarkerTrack { Name = "Events" };
            markers.Markers.Add(new Marker { Time = S(1), EventName = "Flash" });
            markers.Markers.Add(new Marker { Time = S(4.5), EventName = "Shake" });
            sequence.Tracks.Add(markers);
            return sequence;
        }

        VisualElement CreateToolbar()
        {
            var bar = new VisualElement();
            bar.style.flexDirection = FlexDirection.Row;
            bar.style.alignItems = Align.Center;
            bar.style.flexWrap = Wrap.Wrap;
            bar.style.paddingLeft = 4;
            bar.style.paddingTop = 2;
            bar.style.paddingBottom = 2;
            bar.style.backgroundColor = new Color(0.22f, 0.22f, 0.22f);

            playButton = new Button(() => view.TogglePlay()) { text = "Play" };
            undoButton = new Button(() => controller.Undo()) { text = "Undo" };
            redoButton = new Button(() => controller.Redo()) { text = "Redo" };
            var save = new Button(Save) { text = "Save" };
            var load = new Button(Load) { text = "Load" };
            var loop = new Button(() => viewState.LoopEnabled = !viewState.LoopEnabled) { text = "Loop" };
            snapToggle = new Toggle("Snap") { value = viewState.Snap.Enabled };
            snapToggle.RegisterValueChangedCallback(e =>
            {
                viewState.Snap.Enabled = e.newValue;
                viewState.NotifyChanged(ViewStateAspects.Snap);
            });
            snapToggle.labelElement.style.minWidth = 0;
            snapToggle.labelElement.style.color = Color.white;

            statusLabel = new Label();
            statusLabel.style.color = Color.white;
            statusLabel.style.marginLeft = 12;

            var help = new Label(Help);
            help.style.color = new Color(1, 1, 1, 0.55f);
            help.style.fontSize = 10;
            help.style.whiteSpace = WhiteSpace.Normal;
            help.style.width = Length.Percent(100);

            foreach (var element in new VisualElement[] { playButton, undoButton, redoButton, save, load, loop, snapToggle, statusLabel, help })
            {
                bar.Add(element);
            }
            return bar;
        }

        void Save()
        {
            File.WriteAllText(SavePath, serializer.Serialize(controller.Current));
            Debug.Log($"[TimelineSandbox] Saved to {SavePath}");
        }

        void Load()
        {
            if (!File.Exists(SavePath))
            {
                Debug.LogWarning($"[TimelineSandbox] Nothing saved at {SavePath}");
                return;
            }
            try
            {
                controller.Load(serializer.Deserialize(File.ReadAllText(SavePath)));
                Debug.Log($"[TimelineSandbox] Loaded {SavePath}");
            }
            catch (Exception e) when (e is FormatException || e is NotSupportedException)
            {
                Debug.LogError($"[TimelineSandbox] Could not load: {e.Message}");
            }
        }

        void OnMarkerFired(MarkerTrack track, Marker marker)
        {
            lastMarker = marker.EventName;
            Debug.Log($"[TimelineSandbox] Marker {marker.EventName} at {TimeConversion.ToSeconds(marker.Time):0.00}s");
        }

        void OnViewStateChanged(ViewStateAspects aspects)
        {
            if ((aspects & ViewStateAspects.Playing) != 0) playButton.text = viewState.IsPlaying ? "Pause" : "Play";
            if ((aspects & (ViewStateAspects.Playhead | ViewStateAspects.Selection | ViewStateAspects.Loop)) != 0) RefreshStatus();
        }

        void RefreshButtons()
        {
            undoButton.SetEnabled(controller.CanUndo);
            redoButton.SetEnabled(controller.CanRedo);
            RefreshStatus();
        }

        void RefreshStatus()
        {
            binder.ActiveClips.Clear();
            new SequenceEvaluator().Register(new ClipTrackEvaluator(binder)).Evaluate(controller.Current, viewState.Playhead);
            var active = binder.ActiveClips.Length > 0 ? binder.ActiveClips.ToString() : "(none)";
            var loop = viewState.LoopEnabled ? "on" : "off";
            statusLabel.text = $"Active: {active}  Last marker: {lastMarker}  Selected: {viewState.SelectedIds.Count}  Loop: {loop}";
        }
    }
}
