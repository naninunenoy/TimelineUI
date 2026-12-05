namespace TimelineUI.Model
{
    public sealed class Clip : ITrackItem
    {
        public string Id { get; }
        public string Name { get; set; }
        public TimeTick Start { get; set; }
        public TimeTick Length { get; set; }
        public string PayloadJson { get; set; }

        public TimeTick End => Start + Length;

        public Clip(string id = null)
        {
            Id = string.IsNullOrEmpty(id) ? TimelineId.New() : id;
        }

        /// <summary>True if <paramref name="time"/> is in [Start, End).</summary>
        public bool Contains(TimeTick time) => time >= Start && time < End;

        TimeTick ITrackItem.Time
        {
            get => Start;
            set => Start = value;
        }

        TimeTick ITrackItem.Duration => Length;

        public ITrackItem Clone(string newId) =>
            new Clip(newId) { Name = Name, Start = Start, Length = Length, PayloadJson = PayloadJson };
    }
}
