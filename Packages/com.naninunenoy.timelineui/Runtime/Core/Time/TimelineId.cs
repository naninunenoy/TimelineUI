using System;

namespace TimelineUI
{
    /// <summary>Generates unique string ids for model elements.</summary>
    public static class TimelineId
    {
        public static string New() => Guid.NewGuid().ToString("N");
    }
}
