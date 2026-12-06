using System;
using TimelineUI.Playback;
using TimelineUI.View;

namespace TimelineUI.Sandbox
{
    /// <summary>
    /// Connects a <see cref="TimelinePlayer"/> and a <see cref="TimelineView"/>, which do not know each other:
    /// play/pause/scrub requests go to the player; the player's time and state go to the view state.
    /// </summary>
    public sealed class PlaybackViewLink : IDisposable
    {
        readonly TimelinePlayer player;
        readonly TimelineView view;

        public PlaybackViewLink(TimelinePlayer player, TimelineView view)
        {
            this.player = player;
            this.view = view;
            view.PlayRequested += player.Play;
            view.PauseRequested += player.Pause;
            view.PlayheadScrubbed += player.Seek;
            player.TimeChanged += OnTimeChanged;
            player.PlayingChanged += OnPlayingChanged;
            view.ViewState.Changed += OnViewStateChanged;

            view.ViewState.Playhead = player.Time;
            view.ViewState.IsPlaying = player.IsPlaying;
            SyncLoop();
        }

        public void Dispose()
        {
            view.PlayRequested -= player.Play;
            view.PauseRequested -= player.Pause;
            view.PlayheadScrubbed -= player.Seek;
            player.TimeChanged -= OnTimeChanged;
            player.PlayingChanged -= OnPlayingChanged;
            view.ViewState.Changed -= OnViewStateChanged;
        }

        void OnTimeChanged(TimeTick time) => view.ViewState.Playhead = time;

        void OnPlayingChanged(bool playing) => view.ViewState.IsPlaying = playing;

        void OnViewStateChanged(ViewStateAspects aspects)
        {
            if ((aspects & ViewStateAspects.Loop) != 0) SyncLoop();
        }

        void SyncLoop() => player.LoopRange = view.ViewState.LoopEnabled ? view.ViewState.LoopRange : null;
    }
}
