namespace TimelineUI.Model
{
    /// <summary>
    /// A clip: a span of time on a <see cref="ClipTrack"/>. Derive from it to add your own data;
    /// what the clip does during playback is written separately as a ClipBehaviour (TimelineUI.Playback).
    /// </summary>
    public class Clip : TrackItem
    {
        public string Name { get; set; }

        public TimeTick Start
        {
            get => Time;
            set => Time = value;
        }

        public TimeTick Length { get; set; }

        public TimeTick End => Start + Length;

        public override TimeTick Duration => Length;

        public Clip()
        {
        }

        public Clip(string id) : base(id)
        {
        }

        /// <summary>True if <paramref name="time"/> is in [Start, End).</summary>
        public bool Contains(TimeTick time) => time >= Start && time < End;
    }
}
