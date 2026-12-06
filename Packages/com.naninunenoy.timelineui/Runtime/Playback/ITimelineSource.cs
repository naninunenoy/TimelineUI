using TimelineUI.Model;

namespace TimelineUI.Playback
{
    /// <summary>
    /// Something in the scene that holds a sequence and knows how to play it, for tools outside the app:
    /// implement it on a MonoBehaviour to edit and preview it in the editor window (Window > Timeline UI > Preview).
    /// </summary>
    /// <remarks>
    /// Keeping and saving the sequence is up to the implementation. The window edits <see cref="Sequence"/> in place,
    /// and gets it again after a script reload.
    /// </remarks>
    public interface ITimelineSource
    {
        /// <summary>The sequence to show and edit.</summary>
        Sequence Sequence { get; }

        /// <summary>A new evaluator with the behaviours, bindings and property applier to play the sequence with.</summary>
        SequenceEvaluator CreateEvaluator();

        /// <summary>Called after a tool changed <see cref="Sequence"/>, for example to save it or mark it dirty.</summary>
        void OnSequenceChanged();
    }
}
