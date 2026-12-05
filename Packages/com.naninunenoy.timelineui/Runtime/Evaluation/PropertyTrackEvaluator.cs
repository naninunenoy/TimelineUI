using TimelineUI.Model;

namespace TimelineUI.Evaluation
{
    /// <summary>Writes a sampled property value to the bound object.</summary>
    public interface IPropertyApplier
    {
        void Apply(PropertyTrack track, float value);
    }

    /// <summary>Samples a property track and hands the value to an <see cref="IPropertyApplier"/>.</summary>
    public sealed class PropertyTrackEvaluator : TrackEvaluator<PropertyTrack>
    {
        readonly IPropertyApplier applier;

        public PropertyTrackEvaluator(IPropertyApplier applier)
        {
            this.applier = applier ?? throw new System.ArgumentNullException(nameof(applier));
        }

        protected override void Evaluate(PropertyTrack track, TimeTick time) => applier.Apply(track, track.Sample(time));
    }
}
