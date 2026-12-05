using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using TimelineUI.Model;
using TimelineUI.Serialization;
using static TimelineUI.Tests.TestSequences;

namespace TimelineUI.Tests
{
    public class SerializationTests
    {
        [Test]
        public void RoundTripsEveryBuiltInTrackType()
        {
            var original = Full();
            original.FrameRate = new FrameRate(30000, 1001);
            var serializer = new SequenceSerializer();

            var json = serializer.Serialize(original);
            var loaded = serializer.Deserialize(json);

            Assert.That(serializer.Serialize(loaded), Is.EqualTo(json));
            Assert.That(loaded.FrameRate, Is.EqualTo(new FrameRate(30000, 1001)));
            Assert.That(loaded.Tracks.Select(t => t.GetType()), Is.EqualTo(new[] { typeof(ClipTrack), typeof(PropertyTrack), typeof(MarkerTrack) }));

            var property = (PropertyTrack)loaded.FindTrack("property");
            Assert.That(property.PropertyPath, Is.EqualTo("position.x"));
            Assert.That(property.BindingId, Is.EqualTo("cube"));
            Assert.That(property.Keys[1].Interpolation, Is.EqualTo(KeyInterpolation.Constant));
            Assert.That(((Marker)loaded.FindTrack("markers").FindItem("markerA")).PayloadJson, Is.EqualTo("{\"n\":1}"));
            Assert.That(((Clip)loaded.FindTrack("track").FindItem("clip")).Length, Is.EqualTo(Seconds(2)));
        }

        [Test]
        public void TimesAreWrittenAsTicks()
        {
            var json = JObject.Parse(new SequenceSerializer().Serialize(OneClip(out _, out _)));

            Assert.That((int)json["version"], Is.EqualTo(SequenceSerializer.CurrentVersion));
            Assert.That((long)json["tracks"][0]["clips"][0]["start"], Is.EqualTo(TimeConversion.TicksPerSecond));
        }

        [Test]
        public void RejectsNewerVersions()
        {
            var json = JObject.Parse(new SequenceSerializer().Serialize(Full()));
            json["version"] = SequenceSerializer.CurrentVersion + 1;

            Assert.Throws<NotSupportedException>(() => new SequenceSerializer().Deserialize(json.ToString()));
        }

        [Test]
        public void RejectsUnknownTrackTypesAndBrokenJson()
        {
            var json = JObject.Parse(new SequenceSerializer().Serialize(Full()));
            json["tracks"][0]["type"] = "nope";

            Assert.Throws<FormatException>(() => new SequenceSerializer().Deserialize(json.ToString()));
            Assert.Throws<FormatException>(() => new SequenceSerializer().Deserialize("{ not json"));
            Assert.Throws<FormatException>(() => new SequenceSerializer().Deserialize("{}"));
        }
    }
}
