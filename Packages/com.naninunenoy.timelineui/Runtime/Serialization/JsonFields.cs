using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace TimelineUI.Serialization
{
    /// <summary>Lenient readers for JSON fields: a missing or null field gives the default value.</summary>
    public static class JsonFields
    {
        public static string String(JObject json, string name) => json[name]?.Type == JTokenType.Null ? null : (string)json[name];

        public static bool Bool(JObject json, string name) => ValueOrDefault(json, name, t => (bool)t);

        public static long Long(JObject json, string name) => ValueOrDefault(json, name, t => (long)t);

        public static int Int(JObject json, string name) => ValueOrDefault(json, name, t => (int)t);

        public static float Float(JObject json, string name) => ValueOrDefault(json, name, t => (float)t);

        public static TimeTick Time(JObject json, string name) => new TimeTick(Long(json, name));

        /// <summary>The objects in the array field, skipping anything else.</summary>
        public static IEnumerable<JObject> Objects(JObject json, string name)
        {
            if (!(json[name] is JArray array)) yield break;
            foreach (var token in array)
            {
                if (token is JObject obj) yield return obj;
            }
        }

        static T ValueOrDefault<T>(JObject json, string name, Func<JToken, T> convert)
        {
            var token = json[name];
            if (token == null || token.Type == JTokenType.Null) return default;
            try
            {
                return convert(token);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException || e is OverflowException || e is InvalidCastException)
            {
                throw new FormatException(string.Format(CultureInfo.InvariantCulture,
                    "Field '{0}' at {1} has an invalid value.", name, token.Path), e);
            }
        }
    }
}
