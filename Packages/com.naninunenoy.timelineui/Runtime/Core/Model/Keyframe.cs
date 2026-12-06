namespace TimelineUI.Model
{
    public enum KeyInterpolation
    {
        /// <summary>Straight line to the next key.</summary>
        Linear,

        /// <summary>Hold this value until the next key.</summary>
        Constant,
    }

    public sealed class Keyframe : TrackItem
    {
        public float Value { get; set; }

        /// <summary>How the value goes from this key to the next.</summary>
        public KeyInterpolation Interpolation { get; set; }

        public Keyframe()
        {
        }

        public Keyframe(string id) : base(id)
        {
        }
    }
}
