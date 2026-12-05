namespace TimelineUI.Model
{
    public enum KeyInterpolation
    {
        /// <summary>Straight line to the next key.</summary>
        Linear,

        /// <summary>Hold this value until the next key.</summary>
        Constant,
    }

    public sealed class Keyframe : ITrackItem
    {
        public string Id { get; }
        public TimeTick Time { get; set; }
        public float Value { get; set; }

        /// <summary>How the value goes from this key to the next.</summary>
        public KeyInterpolation Interpolation { get; set; }

        public Keyframe(string id = null)
        {
            Id = string.IsNullOrEmpty(id) ? TimelineId.New() : id;
        }

        TimeTick ITrackItem.Duration => TimeTick.Zero;

        public ITrackItem Clone(string newId) =>
            new Keyframe(newId) { Time = Time, Value = Value, Interpolation = Interpolation };
    }
}
