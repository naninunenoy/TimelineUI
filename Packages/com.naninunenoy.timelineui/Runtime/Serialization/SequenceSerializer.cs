using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TimelineUI.Model;
using TimelineUI.Tracks;

namespace TimelineUI.Serialization
{
    /// <summary>
    /// Saves and loads a <see cref="Sequence"/> as JSON. Times are written as integer ticks.
    /// The same JSON works at runtime and in the Editor.
    /// </summary>
    public sealed class SequenceSerializer
    {
        public const string FormatName = "timelineui.sequence";

        /// <summary>The version written by <see cref="Serialize"/>. Raise it when the format changes and add a migration.</summary>
        public const int CurrentVersion = 1;

        readonly TrackRegistry registry;

        public SequenceSerializer(TrackRegistry registry = null)
        {
            this.registry = registry ?? TrackRegistry.CreateDefault();
        }

        public string Serialize(Sequence sequence, bool indented = true)
        {
            if (sequence == null) throw new ArgumentNullException(nameof(sequence));
            var tracks = new JArray();
            foreach (var track in sequence.Tracks)
            {
                if (!registry.TryGet(track.GetType(), out var definition))
                {
                    throw new InvalidOperationException($"No track definition is registered for {track.GetType().Name}.");
                }
                var json = new JObject
                {
                    ["type"] = definition.TypeName,
                    ["id"] = track.Id,
                    ["name"] = track.Name,
                    ["bindingId"] = track.BindingId,
                    ["muted"] = track.Muted,
                    ["locked"] = track.Locked,
                };
                definition.Write(track, json);
                tracks.Add(json);
            }

            var root = new JObject
            {
                ["format"] = FormatName,
                ["version"] = CurrentVersion,
                ["id"] = sequence.Id,
                ["duration"] = sequence.Duration.Value,
                ["frameRate"] = new JObject
                {
                    ["numerator"] = sequence.FrameRate.Numerator,
                    ["denominator"] = sequence.FrameRate.Denominator,
                },
                ["tracks"] = tracks,
            };
            return root.ToString(indented ? Formatting.Indented : Formatting.None);
        }

        /// <exception cref="FormatException">The text is not a valid sequence.</exception>
        /// <exception cref="NotSupportedException">The file was written by a newer version.</exception>
        public Sequence Deserialize(string text)
        {
            JObject root;
            try
            {
                root = JObject.Parse(text);
            }
            catch (JsonException e)
            {
                throw new FormatException("The text is not valid JSON.", e);
            }

            if (JsonFields.String(root, "format") != FormatName) throw new FormatException("Not a TimelineUI sequence.");
            var version = JsonFields.Int(root, "version");
            if (version < 1) throw new FormatException("The format version is missing.");
            if (version > CurrentVersion)
            {
                throw new NotSupportedException($"Format version {version} is newer than the supported version {CurrentVersion}.");
            }
            root = Migrate(root, version);

            var sequence = new Sequence(JsonFields.String(root, "id"))
            {
                Duration = JsonFields.Time(root, "duration"),
                FrameRate = ReadFrameRate(root["frameRate"] as JObject),
            };

            foreach (var json in JsonFields.Objects(root, "tracks"))
            {
                var typeName = JsonFields.String(json, "type");
                if (typeName == null || !registry.TryGet(typeName, out var definition))
                {
                    throw new FormatException($"Unknown track type '{typeName}'. Register its TrackDefinition before loading.");
                }
                var track = definition.CreateTrack(JsonFields.String(json, "id"));
                track.Name = JsonFields.String(json, "name");
                track.BindingId = JsonFields.String(json, "bindingId");
                track.Muted = JsonFields.Bool(json, "muted");
                track.Locked = JsonFields.Bool(json, "locked");
                definition.Read(track, json);
                sequence.Tracks.Add(track);
            }
            return sequence;
        }

        /// <summary>Brings older JSON up to <see cref="CurrentVersion"/>, one version at a time.</summary>
        static JObject Migrate(JObject root, int version)
        {
            // No older versions yet. Add steps like:
            // if (version < 2) { ...rewrite root...; version = 2; }
            return root;
        }

        static FrameRate ReadFrameRate(JObject json)
        {
            if (json == null) return FrameRate.Fps60;
            var numerator = JsonFields.Int(json, "numerator");
            var denominator = JsonFields.Int(json, "denominator");
            if (numerator <= 0 || denominator <= 0) throw new FormatException("The frame rate is invalid.");
            return new FrameRate(numerator, denominator);
        }
    }
}
