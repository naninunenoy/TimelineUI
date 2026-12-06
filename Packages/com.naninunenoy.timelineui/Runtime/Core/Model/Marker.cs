namespace TimelineUI.Model
{
    /// <summary>
    /// An event at a time on a <see cref="MarkerTrack"/>. Derive from it to add your own data.
    /// </summary>
    public class Marker : TrackItem
    {
        public string EventName { get; set; }

        public Marker()
        {
        }

        public Marker(string id) : base(id)
        {
        }
    }
}
