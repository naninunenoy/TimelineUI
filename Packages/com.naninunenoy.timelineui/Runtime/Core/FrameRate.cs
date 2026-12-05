using System;

namespace TimelineUI
{
    /// <summary>Frames per second as a fraction, e.g. 30000/1001 for 29.97 fps.</summary>
    public readonly struct FrameRate : IEquatable<FrameRate>
    {
        public static readonly FrameRate Fps24 = new FrameRate(24);
        public static readonly FrameRate Fps25 = new FrameRate(25);
        public static readonly FrameRate Fps30 = new FrameRate(30);
        public static readonly FrameRate Fps60 = new FrameRate(60);

        public readonly int Numerator;
        public readonly int Denominator;

        public FrameRate(int numerator, int denominator = 1)
        {
            if (numerator <= 0) throw new ArgumentOutOfRangeException(nameof(numerator));
            if (denominator <= 0) throw new ArgumentOutOfRangeException(nameof(denominator));
            Numerator = numerator;
            Denominator = denominator;
        }

        public double FramesPerSecond => (double)Numerator / Denominator;

        /// <summary>False for default(FrameRate).</summary>
        public bool IsValid => Numerator > 0 && Denominator > 0;

        public bool Equals(FrameRate other) => Numerator == other.Numerator && Denominator == other.Denominator;
        public override bool Equals(object obj) => obj is FrameRate other && Equals(other);
        public override int GetHashCode() => (Numerator * 397) ^ Denominator;
        public static bool operator ==(FrameRate a, FrameRate b) => a.Equals(b);
        public static bool operator !=(FrameRate a, FrameRate b) => !a.Equals(b);

        public override string ToString() =>
            Denominator == 1 ? $"{Numerator} fps" : $"{Numerator}/{Denominator} fps";
    }
}
