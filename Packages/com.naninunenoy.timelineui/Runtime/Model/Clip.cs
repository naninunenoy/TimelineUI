namespace TimelineUI.Model
{
    public sealed class Clip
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
    }
}
