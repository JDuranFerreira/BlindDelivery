using System;
using BlindDelivery.Core.OptIn;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    public sealed class FpsMonitorTests
    {
        [Test]
        public void SingleFrameWindow_KeepsTheWorstFrame()
        {
            var monitor = new FpsMonitor(1);

            monitor.AddFrame(0.1f); // 10 fps
            monitor.AddFrame(0.02f); // 50 fps

            Assert.That(monitor.WorstFps, Is.EqualTo(10f).Within(0.01f),
                "A one-frame window must still remember the slowest frame it saw.");
        }

        [Test]
        public void ZeroFrameWindow_IsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FpsMonitor(0));
        }
    }
}
