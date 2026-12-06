using System;

namespace TimelineUI
{
    /// <summary>The half-open range [Start, End).</summary>
    public readonly struct TimeRange : IEquatable<TimeRange>
    {
        public readonly TimeTick Start;
        public readonly TimeTick End;

        public TimeRange(TimeTick start, TimeTick end)
        {
            Start = start;
            End = end;
        }

        /// <summary>Builds a range from two times in either order.</summary>
        public static TimeRange FromUnordered(TimeTick a, TimeTick b) => a <= b ? new TimeRange(a, b) : new TimeRange(b, a);

        public TimeTick Length => End - Start;
        public bool IsEmpty => End <= Start;
        public bool Contains(TimeTick time) => time >= Start && time < End;

        public bool Equals(TimeRange other) => Start == other.Start && End == other.End;
        public override bool Equals(object obj) => obj is TimeRange other && Equals(other);
        public override int GetHashCode() => (Start.GetHashCode() * 397) ^ End.GetHashCode();
        public override string ToString() => $"[{Start}, {End})";
    }
}
