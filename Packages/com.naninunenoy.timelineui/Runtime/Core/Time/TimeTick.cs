using System;

namespace TimelineUI
{
    /// <summary>
    /// Integer time value used everywhere in the model.
    /// Convert to seconds and frames only through <see cref="TimeConversion"/>, and to pixels only through TimeAxis (TimelineUI.View).
    /// </summary>
    public readonly struct TimeTick : IEquatable<TimeTick>, IComparable<TimeTick>
    {
        public static readonly TimeTick Zero = new TimeTick(0);
        public static readonly TimeTick MinValue = new TimeTick(long.MinValue);
        public static readonly TimeTick MaxValue = new TimeTick(long.MaxValue);

        public readonly long Value;

        public TimeTick(long value)
        {
            Value = value;
        }

        public static TimeTick Min(TimeTick a, TimeTick b) => a.Value <= b.Value ? a : b;
        public static TimeTick Max(TimeTick a, TimeTick b) => a.Value >= b.Value ? a : b;

        public static TimeTick operator +(TimeTick a, TimeTick b) => new TimeTick(a.Value + b.Value);
        public static TimeTick operator -(TimeTick a, TimeTick b) => new TimeTick(a.Value - b.Value);
        public static TimeTick operator -(TimeTick a) => new TimeTick(-a.Value);
        public static bool operator ==(TimeTick a, TimeTick b) => a.Value == b.Value;
        public static bool operator !=(TimeTick a, TimeTick b) => a.Value != b.Value;
        public static bool operator <(TimeTick a, TimeTick b) => a.Value < b.Value;
        public static bool operator >(TimeTick a, TimeTick b) => a.Value > b.Value;
        public static bool operator <=(TimeTick a, TimeTick b) => a.Value <= b.Value;
        public static bool operator >=(TimeTick a, TimeTick b) => a.Value >= b.Value;

        public bool Equals(TimeTick other) => Value == other.Value;
        public override bool Equals(object obj) => obj is TimeTick other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();
        public int CompareTo(TimeTick other) => Value.CompareTo(other.Value);
        public override string ToString() => Value.ToString();
    }
}
