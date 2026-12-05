using NUnit.Framework;
using TimelineUI.View;

namespace TimelineUI.Tests
{
    public class TimeConversionTests
    {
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
        public void TimeAxisRoundTrips()
        {
            var axis = new TimeAxis(100, TimeConversion.FromSeconds(2));
            Assert.That(axis.TimeToPixel(TimeConversion.FromSeconds(3)), Is.EqualTo(100f));
            Assert.That(axis.PixelToTime(50f), Is.EqualTo(TimeConversion.FromSeconds(2.5)));
            Assert.That(axis.PixelsToDuration(-100f), Is.EqualTo(TimeConversion.FromSeconds(-1)));
        }
    }
}
