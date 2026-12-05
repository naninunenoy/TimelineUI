using System.Collections.Generic;

namespace TimelineUI.Model
{
    /// <summary>Animates one float property of the bound object with keyframes.</summary>
    public sealed class PropertyTrack : Track<Keyframe>
    {
        public string PropertyPath { get; set; }

        /// <summary>The value when the track has no keys.</summary>
        public float DefaultValue { get; set; }

        public List<Keyframe> Keys => ItemList;

        public PropertyTrack(string id = null) : base(id)
        {
        }

        /// <summary>
        /// The value at <paramref name="time"/>, a pure function of time. Before the first key and after the
        /// last key the value holds. Keys at the same time: the later one in the list wins.
        /// </summary>
        public float Sample(TimeTick time)
        {
            Keyframe previous = null;
            Keyframe next = null;
            foreach (var key in ItemList)
            {
                if (key.Time <= time)
                {
                    if (previous == null || key.Time >= previous.Time) previous = key;
                }
                else if (next == null || key.Time < next.Time)
                {
                    next = key;
                }
            }

            if (previous == null) return next?.Value ?? DefaultValue;
            if (next == null || previous.Interpolation == KeyInterpolation.Constant) return previous.Value;

            var t = (double)(time - previous.Time).Value / (next.Time - previous.Time).Value;
            return (float)(previous.Value + (next.Value - previous.Value) * t);
        }
    }
}
