namespace TimelineUI.Model
{
    public abstract class Track
    {
        public string Id { get; }
        public string Name { get; set; }

        /// <summary>Resolved to a scene object at load time. Never serialize scene references directly.</summary>
        public string BindingId { get; set; }

        public bool Muted { get; set; }
        public bool Locked { get; set; }

        protected Track(string id)
        {
            Id = string.IsNullOrEmpty(id) ? TimelineId.New() : id;
        }
    }
}
