using NUnit.Framework;
using TimelineUI.View;

namespace TimelineUI.Tests
{
    public class TimeConversionTests
    {
        static readonly FrameRate Ntsc = new FrameRate(30000, 1001);

        [Test]
        public void OneSecondIsTicksPerSecond()
        {
            Assert.That(TimeConversion.FromSeconds(1).Value, Is.EqualTo(TimeConversion.TicksPerSecond));
            Assert.That(TimeConversion.ToSeconds(new TimeTick(TimeConversion.TicksPerSecond)), Is.EqualTo(1.0));
        }

        [TestCase(24)]
        [TestCase(25)]
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void CommonFrameRatesDivideTicksPerSecond(int framesPerSecond)
        {
            Assert.That(TimeConversion.TicksPerSecond % framesPerSecond, Is.Zero);
        }

        [Test]
        public void FramesRoundTripExactly()
        {
            foreach (var rate in new[] { FrameRate.Fps24, FrameRate.Fps30, FrameRate.Fps60, Ntsc })
            {
                foreach (var frame in new long[] { 0, 1, 29, 30, 1000, 123456 })
                {
                    Assert.That(TimeConversion.ToFrames(TimeConversion.FromFrames(frame, rate), rate), Is.EqualTo(frame), $"{rate} frame {frame}");
                }
            }
        }

        [Test]
        public void ToFramesFloorsAndToNearestFrameRounds()
        {
            var rate = FrameRate.Fps30;
            var almostFrame2 = TimeConversion.FromFrames(2, rate) - new TimeTick(1);
            Assert.That(TimeConversion.ToFrames(almostFrame2, rate), Is.EqualTo(1));
            Assert.That(TimeConversion.ToNearestFrame(almostFrame2, rate), Is.EqualTo(2));
            Assert.That(TimeConversion.ToFrames(new TimeTick(-1), rate), Is.EqualTo(-1));
        }

        [Test]
        public void TimecodeFormatting()
        {
            var time = TimeConversion.FromSeconds(3661) + TimeConversion.FromFrames(5, FrameRate.Fps30);
            Assert.That(TimeConversion.FormatTimecode(time, FrameRate.Fps30), Is.EqualTo("01:01:01:05"));
            Assert.That(TimeConversion.Format(TimeConversion.FromSeconds(2), FrameRate.Fps30, TimeDisplayMode.Frames), Is.EqualTo("60"));
            Assert.That(TimeConversion.Format(TimeConversion.FromSeconds(1.5), FrameRate.Fps30, TimeDisplayMode.Seconds), Is.EqualTo("1.50s"));
        }

        [Test]
        public void TimeAxisRoundTrips()
        {
            var axis = new TimeAxis(100, TimeConversion.FromSeconds(2));
            Assert.That(axis.TimeToPixel(TimeConversion.FromSeconds(3)), Is.EqualTo(100f));
            Assert.That(axis.PixelToTime(50f), Is.EqualTo(TimeConversion.FromSeconds(2.5)));
            Assert.That(axis.PixelsToDuration(-100f), Is.EqualTo(TimeConversion.FromSeconds(-1)));
        }
    }
}
