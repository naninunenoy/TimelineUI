using System;
using System.Collections.Generic;

namespace TimelineUI.Model
{
    public sealed class ClipTrack : Track<Clip>
    {
        Type defaultClipType = typeof(Clip);

        public List<Clip> Clips => ItemList;

        /// <summary>
        /// The clip type the UI creates on this track. Must derive from <see cref="Clip"/>
        /// and have a public parameterless constructor.
        /// </summary>
        public Type DefaultClipType
        {
            get => defaultClipType;
            set => defaultClipType = TypeCheck.Require<Clip>(value, nameof(value));
        }

        public ClipTrack(string id = null) : base(id)
        {
        }
    }
}
