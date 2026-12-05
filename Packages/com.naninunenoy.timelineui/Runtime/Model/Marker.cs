namespace TimelineUI.Model
{
    public sealed class Marker : ITrackItem
    {
        public string Id { get; }
        public TimeTick Time { get; set; }
        public string EventName { get; set; }
        public string PayloadJson { get; set; }

        public Marker(string id = null)
        {
            Id = string.IsNullOrEmpty(id) ? TimelineId.New() : id;
        }

        TimeTick ITrackItem.Duration => TimeTick.Zero;

        public ITrackItem Clone(string newId) =>
            new Marker(newId) { Time = Time, EventName = EventName, PayloadJson = PayloadJson };
    }
}
