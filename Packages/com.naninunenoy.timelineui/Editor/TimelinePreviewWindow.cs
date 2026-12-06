using System;
using TimelineUI.Editing;
using TimelineUI.Model;
using TimelineUI.Playback;
using TimelineUI.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.ShortcutManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace TimelineUI.Editor
{
    /// <summary>
    /// Edits the timeline of the selected <see cref="ITimelineSource"/> and plays it outside Play Mode.
    /// </summary>
    /// <remarks>
    /// Scrubbing or playing starts a preview: the timeline changes the scene. Ending the preview disposes the player,
    /// which exits and destroys the clip behaviours and puts back the state recorded through <see cref="StateRecorder"/>.
    /// The preview ends before the scene is saved (and starts again after), before a scene closes, before Play Mode,
    /// and when the window closes. Script reloads wait until the preview ends.
    /// </remarks>
    public sealed class TimelinePreviewWindow : EditorWindow
    {
        const double MaxStepSeconds = 0.25;

        // Serialized, so that the window finds its source again after a script reload or Play Mode.
        [SerializeField] MonoBehaviour sourceObject;

        ITimelineSource source;
        TimelineController controller;
        TimelineViewState viewState;
        TimelineView view;
        ItemInspector inspector;
        TimelinePlayer player;
        bool reloadLocked;
        bool resumeAfterSave;
        double lastUpdateTime;

        TwoPaneSplitView split;
        Label message;
        Label sourceLabel;
        ToolbarToggle previewToggle;
        ToolbarButton playButton;
        ToolbarButton undoButton;
        ToolbarButton redoButton;

        bool IsPreviewing => player != null;

        [MenuItem("Window/Timeline UI/Preview")]
        public static void Open() => GetWindow<TimelinePreviewWindow>("Timeline UI");

        // Ctrl+Z / Ctrl+Y reach the editor's own undo (of the scene) before the window's UI sees them.
        // These shortcuts belong to this window, so they win while it has focus, wherever the focus is inside it.
        [Shortcut("Timeline UI/Undo", typeof(TimelinePreviewWindow), KeyCode.Z, ShortcutModifiers.Action)]
        static void UndoShortcut(ShortcutArguments args) => (args.context as TimelinePreviewWindow)?.controller?.Undo();

        [Shortcut("Timeline UI/Redo", typeof(TimelinePreviewWindow), KeyCode.Y, ShortcutModifiers.Action)]
        static void RedoShortcut(ShortcutArguments args) => (args.context as TimelinePreviewWindow)?.controller?.Redo();

        [Shortcut("Timeline UI/Redo (Shift+Z)", typeof(TimelinePreviewWindow), KeyCode.Z, ShortcutModifiers.Action | ShortcutModifiers.Shift)]
        static void RedoShiftShortcut(ShortcutArguments args) => (args.context as TimelinePreviewWindow)?.controller?.Redo();

        void OnEnable()
        {
            viewState = new TimelineViewState { PixelsPerSecond = 120 };
            view = new TimelineView(viewState);
            inspector = new ItemInspector(viewState);
            view.PlayRequested += OnPlayRequested;
            view.PauseRequested += OnPauseRequested;
            view.PlayheadScrubbed += OnPlayheadScrubbed;
            viewState.Changed += OnViewStateChanged;
            BuildLayout();

            lastUpdateTime = EditorApplication.timeSinceStartup;
            EditorApplication.update += OnEditorUpdate;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload += StopPreview;
            EditorSceneManager.sceneSaving += OnSceneSaving;
            EditorSceneManager.sceneSaved += OnSceneSaved;
            EditorSceneManager.sceneClosing += OnSceneClosing;

            if (!EditorApplication.isPlayingOrWillChangePlaymode) Bind(AsSource(sourceObject) ?? FindInSelection());
            Refresh();
        }

        void OnDisable()
        {
            Unbind();
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= StopPreview;
            EditorSceneManager.sceneSaving -= OnSceneSaving;
            EditorSceneManager.sceneSaved -= OnSceneSaved;
            EditorSceneManager.sceneClosing -= OnSceneClosing;
            view.PlayRequested -= OnPlayRequested;
            view.PauseRequested -= OnPauseRequested;
            view.PlayheadScrubbed -= OnPlayheadScrubbed;
            viewState.Changed -= OnViewStateChanged;
        }

        void OnSelectionChange()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var selected = FindInSelection();
            if (selected != null) Bind(selected);
        }

        // ---- Source ----

        static ITimelineSource AsSource(Object obj) => obj != null ? obj as ITimelineSource : null;

        static ITimelineSource FindInSelection()
        {
            var gameObject = Selection.activeGameObject;
            return gameObject != null ? gameObject.GetComponent<ITimelineSource>() : null;
        }

        void Bind(ITimelineSource newSource)
        {
            if (newSource != null && ReferenceEquals(newSource, source)) return;
            Unbind();
            sourceObject = newSource as MonoBehaviour;
            if (newSource == null) return;

            try
            {
                var sequence = newSource.Sequence;
                if (sequence == null) return;
                controller = new TimelineController(sequence);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return;
            }
            source = newSource;
            controller.Changed += OnModelChanged;
            controller.HistoryChanged += Refresh;
            view.SetModelSource(controller);
            controller.Attach(view);
            inspector.SetModelSource(controller);
            controller.Attach(inspector);
            viewState.IsPlaying = false;
            viewState.Playhead = TimeTick.Zero;
            Refresh();
        }

        /// <summary>Ends the preview and lets go of the source. <see cref="sourceObject"/> is kept, to bind it again later.</summary>
        void Unbind()
        {
            StopPreview();
            if (controller != null)
            {
                controller.Detach(view);
                controller.Detach(inspector);
                controller.Changed -= OnModelChanged;
                controller.HistoryChanged -= Refresh;
                view.SetModelSource(null);
                inspector.SetModelSource(null);
                controller = null;
            }
            source = null;
            Refresh();
        }

        void OnModelChanged(ModelChange change)
        {
            try
            {
                source?.OnSequenceChanged();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            RepaintScene();
        }

        // ---- Preview ----

        bool StartPreview()
        {
            if (IsPreviewing) return true;
            if (controller == null || EditorApplication.isPlayingOrWillChangePlaymode) return false;

            SequenceEvaluator evaluator;
            try
            {
                evaluator = source.CreateEvaluator() ?? new SequenceEvaluator();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return false;
            }

            EditorApplication.LockReloadAssemblies();
            reloadLocked = true;
            player = new TimelinePlayer(controller, evaluator);
            player.TimeChanged += OnPlayerTimeChanged;
            player.PlayingChanged += OnPlayerPlayingChanged;
            SyncLoop();
            player.Seek(viewState.Playhead);
            lastUpdateTime = EditorApplication.timeSinceStartup;
            Refresh();
            RepaintScene();
            return true;
        }

        void StopPreview()
        {
            if (IsPreviewing)
            {
                player.TimeChanged -= OnPlayerTimeChanged;
                player.PlayingChanged -= OnPlayerPlayingChanged;
                player.Dispose();
                player = null;
                viewState.IsPlaying = false;
                RepaintScene();
            }
            if (reloadLocked)
            {
                reloadLocked = false;
                EditorApplication.UnlockReloadAssemblies();
            }
            Refresh();
        }

        void OnEditorUpdate()
        {
            var now = EditorApplication.timeSinceStartup;
            var delta = Math.Min(now - lastUpdateTime, MaxStepSeconds);
            lastUpdateTime = now;

            // The source was destroyed (deleted from the scene, or its scene was unloaded).
            if (source != null && source is Object obj && obj == null)
            {
                Unbind();
                sourceObject = null;
                return;
            }
            if (!IsPreviewing || !player.IsPlaying) return;
            player.Update(delta);
            RepaintScene();
        }

        static void RepaintScene()
        {
            SceneView.RepaintAll();
            EditorApplication.QueuePlayerLoopUpdate();
        }

        // ---- View and player ----

        void OnPlayRequested()
        {
            if (StartPreview()) player.Play();
        }

        void OnPauseRequested() => player?.Pause();

        void OnPlayheadScrubbed(TimeTick time)
        {
            if (StartPreview()) player.Seek(time);
        }

        void OnPlayerTimeChanged(TimeTick time)
        {
            viewState.Playhead = time;
            RepaintScene();
        }

        void OnPlayerPlayingChanged(bool playing)
        {
            viewState.IsPlaying = playing;
            Refresh();
        }

        void OnViewStateChanged(ViewStateAspects aspects)
        {
            if ((aspects & ViewStateAspects.Loop) != 0) SyncLoop();
        }

        void SyncLoop()
        {
            if (player != null) player.LoopRange = viewState.LoopEnabled ? viewState.LoopRange : null;
        }

        // ---- Editor events ----

        void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode) Unbind();
            else if (change == PlayModeStateChange.EnteredEditMode) Bind(AsSource(sourceObject) ?? FindInSelection());
            Refresh();
        }

        void OnSceneSaving(Scene scene, string path)
        {
            if (!IsPreviewing) return;
            resumeAfterSave = true;
            StopPreview();
        }

        void OnSceneSaved(Scene scene)
        {
            if (!resumeAfterSave) return;
            resumeAfterSave = false;
            // Wait until every scene of this save is written.
            EditorApplication.delayCall += () =>
            {
                if (this != null) StartPreview();
            };
        }

        void OnSceneClosing(Scene scene, bool removingScene)
        {
            StopPreview();
            if (sourceObject != null && sourceObject.gameObject.scene == scene)
            {
                Unbind();
                sourceObject = null;
            }
        }

        // ---- Layout ----

        void BuildLayout()
        {
            var root = rootVisualElement;
            root.Clear();

            var toolbar = new Toolbar();
            previewToggle = new ToolbarToggle { text = "Preview", tooltip = "Play the timeline in the scene. Turning it off puts the scene back." };
            previewToggle.RegisterValueChangedCallback(e =>
            {
                if (e.newValue) StartPreview();
                else StopPreview();
            });
            playButton = new ToolbarButton(() => view.TogglePlay());
            undoButton = new ToolbarButton(() => controller?.Undo()) { text = "Undo" };
            redoButton = new ToolbarButton(() => controller?.Redo()) { text = "Redo" };
            var loopButton = new ToolbarButton(() => viewState.LoopEnabled = !viewState.LoopEnabled) { text = "Loop" };
            sourceLabel = new Label();
            sourceLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
            sourceLabel.style.marginLeft = 8;
            foreach (var element in new VisualElement[] { previewToggle, playButton, loopButton, undoButton, redoButton, sourceLabel })
            {
                toolbar.Add(element);
            }
            root.Add(toolbar);

            message = new Label();
            message.style.whiteSpace = WhiteSpace.Normal;
            message.style.paddingLeft = 8;
            message.style.paddingTop = 8;
            root.Add(message);

            // The timeline on the left, the inspector of the selected item on the right.
            split = new TwoPaneSplitView(1, 260, TwoPaneSplitViewOrientation.Horizontal);
            split.style.flexGrow = 1;
            split.Add(view);
            split.Add(inspector);
            root.Add(split);
        }

        void Refresh()
        {
            if (view == null || previewToggle == null) return;
            var playing = EditorApplication.isPlayingOrWillChangePlaymode;
            var bound = controller != null;

            message.text = playing
                ? "Not available in Play Mode."
                : "Select a GameObject with a component that implements ITimelineSource.";
            message.style.display = bound ? DisplayStyle.None : DisplayStyle.Flex;
            split.style.display = bound ? DisplayStyle.Flex : DisplayStyle.None;

            previewToggle.SetValueWithoutNotify(IsPreviewing);
            previewToggle.SetEnabled(bound);
            playButton.text = IsPreviewing && player.IsPlaying ? "Pause" : "Play";
            playButton.SetEnabled(bound);
            undoButton.SetEnabled(bound && controller.CanUndo);
            redoButton.SetEnabled(bound && controller.CanRedo);
            sourceLabel.text = bound && sourceObject != null ? sourceObject.name : "";
        }
    }
}
