using System;
using System.Linq;
using TimelineUI.Editing;
using TimelineUI.Model;
using TimelineUI.Playback;
using TimelineUI.View;
using UnityEngine;
using UnityEngine.UIElements;

namespace TimelineUI.Sandbox
{
    /// <summary>
    /// Manual test bed. Shows how an app puts the pieces together:
    /// user-defined clips and behaviours (SandboxClips.cs), the controller (edits and undo),
    /// the player (playback) and the view (UI), connected by PlaybackViewLink.
    /// Outside Play Mode, select it and open Window > Timeline UI > Preview to edit and preview the same timeline.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class TimelineSandbox : MonoBehaviour, ITimelineSource
    {
        const string Help =
            "Drag: move   Click/Shift/Ctrl: select   Drag empty: rubber band   Double-click lane: add   Del: delete   " +
            "Ctrl+C/X/V: copy/cut/paste at playhead   Ctrl+Z/Y: undo/redo   Space: play   ←/→: frame   " +
            "I/O/L: loop in/out/toggle   Shift+drag ruler: loop   Wheel: zoom   Shift+wheel: time   Ctrl+wheel: scroll";

        [Tooltip("The object the tracks are bound to. In Play Mode a cube is created when empty.")]
        [SerializeField] GameObject target;

        // Built in code and not saved: edits last until the next script reload or Play Mode.
        [NonSerialized] Sequence sequence;

        TimelineController controller;
        TimelineViewState viewState;
        TimelineView view;
        ItemInspector inspector;
        TimelinePlayer player;
        PlaybackViewLink link;
        GameObject cube;
        bool createdCube;
        Button playButton;
        Button undoButton;
        Button redoButton;
        Label statusLabel;
        string lastMarker = "-";

        void OnEnable()
        {
            createdCube = target == null;
            cube = createdCube ? GameObject.CreatePrimitive(PrimitiveType.Cube) : target;
            if (createdCube) cube.name = "Sandbox Cube";

            controller = new TimelineController(Sequence);
            player = new TimelinePlayer(controller, CreateEvaluator(cube));
            player.MarkerFired += OnMarkerFired;

            viewState = new TimelineViewState { PixelsPerSecond = 120 };
            view = new TimelineView(viewState);
            view.SetModelSource(controller);
            controller.Attach(view);
            // The inspector shares the view state (selection) and reports its edits to the same controller.
            inspector = new ItemInspector(viewState);
            inspector.SetModelSource(controller);
            controller.Attach(inspector);
            link = new PlaybackViewLink(player, view);

            controller.HistoryChanged += RefreshButtons;
            viewState.Changed += OnViewStateChanged;

            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            var spacer = new VisualElement { pickingMode = PickingMode.Ignore };
            spacer.style.flexGrow = 1;
            root.Add(spacer);
            root.Add(CreateToolbar());
            var panel = new VisualElement();
            panel.style.flexDirection = FlexDirection.Row;
            panel.style.height = 260;
            view.style.flexGrow = 1;
            inspector.style.width = 260;
            inspector.style.backgroundColor = new Color(0.2f, 0.2f, 0.2f);
            inspector.style.color = Color.white;
            panel.Add(view);
            panel.Add(inspector);
            root.Add(panel);

            player.Evaluate();
            RefreshButtons();
            view.Focus();
        }

        void OnDisable()
        {
            if (controller == null) return;
            link.Dispose();
            controller.Detach(view);
            controller.Detach(inspector);
            inspector.SetModelSource(null);
            controller.HistoryChanged -= RefreshButtons;
            viewState.Changed -= OnViewStateChanged;
            player.MarkerFired -= OnMarkerFired;
            player.Dispose();
            view.SetModelSource(null);
            view.RemoveFromHierarchy();
            inspector.RemoveFromHierarchy();
            if (createdCube && cube != null) Destroy(cube);
            controller = null;
        }

        void Update()
        {
            player?.Update(Time.deltaTime);
        }

        // ---- ITimelineSource: what the editor preview window uses ----

        public Sequence Sequence => sequence ??= CreateSequence();

        public SequenceEvaluator CreateEvaluator() => CreateEvaluator(target);

        // A real app would save the sequence here, or mark the asset that holds it dirty.
        public void OnSequenceChanged()
        {
        }

        static SequenceEvaluator CreateEvaluator(GameObject boundObject)
        {
            // Behaviours for the user-defined clip types, found in this assembly.
            var behaviours = new ClipBehaviourRegistry();
            behaviours.RegisterFromAssemblies(new[] { typeof(TimelineSandbox).Assembly });
            var bindings = new BindingTable();
            if (boundObject != null) bindings.Set("cube", boundObject);
            return new SequenceEvaluator(behaviours, bindings, new PositionApplier());
        }

        static Sequence CreateSequence()
        {
            TimeTick S(double seconds) => TimeConversion.FromSeconds(seconds);

            var sequence = new Sequence { Duration = S(10), FrameRate = FrameRate.Fps30 };

            var tint = new ClipTrack { Name = "Tint", BindingId = "cube", DefaultClipType = typeof(TintClip) };
            tint.Clips.Add(new TintClip { Name = "Red", Start = S(0.5), Length = S(2) });
            tint.Clips.Add(new TintClip { Name = "Blue", Start = S(5), Length = S(2.5), Color = new Color(0.2f, 0.4f, 1f) });
            sequence.Tracks.Add(tint);

            var spawn = new ClipTrack { Name = "Spawn", BindingId = "cube", DefaultClipType = typeof(SpawnClip) };
            spawn.Clips.Add(new SpawnClip { Name = "Sphere", Start = S(1.5), Length = S(2) });
            spawn.Clips.Add(new SpawnClip { Name = "Capsule", Start = S(6), Length = S(1.5), Shape = PrimitiveType.Capsule });
            sequence.Tracks.Add(spawn);

            var x = new PropertyTrack { Name = "Cube X", BindingId = "cube", PropertyPath = "position.x" };
            x.Keys.Add(new Model.Keyframe { Time = S(0), Value = -3 });
            x.Keys.Add(new Model.Keyframe { Time = S(3), Value = 3 });
            x.Keys.Add(new Model.Keyframe { Time = S(6), Value = -3 });
            sequence.Tracks.Add(x);

            var y = new PropertyTrack { Name = "Cube Y", BindingId = "cube", PropertyPath = "position.y" };
            y.Keys.Add(new Model.Keyframe { Time = S(0), Value = 0, Interpolation = KeyInterpolation.Constant });
            y.Keys.Add(new Model.Keyframe { Time = S(4), Value = 1.5f });
            sequence.Tracks.Add(y);

            var events = new MarkerTrack { Name = "Events", DefaultMarkerType = typeof(LogMarker) };
            events.Markers.Add(new LogMarker { Time = S(1), EventName = "Flash", Message = "Flash!" });
            events.Markers.Add(new LogMarker { Time = S(4.5), EventName = "Shake", Message = "Shake!" });
            sequence.Tracks.Add(events);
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
            var loop = new Button(() => viewState.LoopEnabled = !viewState.LoopEnabled) { text = "Loop" };
            var snap = new Toggle("Snap") { value = viewState.Snap.Enabled };
            snap.RegisterValueChangedCallback(e =>
            {
                viewState.Snap.Enabled = e.newValue;
                viewState.NotifyChanged(ViewStateAspects.Snap);
            });
            snap.labelElement.style.minWidth = 0;
            snap.labelElement.style.color = Color.white;

            statusLabel = new Label();
            statusLabel.style.color = Color.white;
            statusLabel.style.marginLeft = 12;

            var help = new Label(Help);
            help.style.color = new Color(1, 1, 1, 0.55f);
            help.style.fontSize = 10;
            help.style.whiteSpace = WhiteSpace.Normal;
            help.style.width = Length.Percent(100);

            foreach (var element in new VisualElement[] { playButton, undoButton, redoButton, loop, snap, statusLabel, help })
            {
                bar.Add(element);
            }
            return bar;
        }

        void OnMarkerFired(MarkerTrack track, Marker marker)
        {
            lastMarker = marker.EventName;
            if (marker is LogMarker log) Debug.Log($"[TimelineSandbox] {log.Message} ({TimeConversion.ToSeconds(marker.Time):0.00}s)");
            RefreshStatus();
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
            var sequence = controller.Current;
            var active = player.Evaluator.ActiveClipIds
                .Select(id => sequence.TryFindItem(id, out _, out Clip clip) ? clip.Name : id)
                .ToArray();
            var activeText = active.Length > 0 ? string.Join(", ", active) : "(none)";
            var loop = viewState.LoopEnabled ? "on" : "off";
            statusLabel.text = $"Active: {activeText}  Last marker: {lastMarker}  Selected: {viewState.SelectedIds.Count}  Loop: {loop}";
        }
    }
}
