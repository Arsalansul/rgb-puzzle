using NUnit.Framework;
using RGBPixelCanvas.Canvas;
using UnityEngine;

namespace RGBPixelCanvas.Tests
{
    public sealed class RgbCanvasModelTests
    {
        [Test]
        public void AddCircle_AccumulatesOnlySelectedChannelAndSaturates()
        {
            var model = new RgbCanvasModel(16, 16);
            model.TryConsumeDirty(out _);

            model.AddCircle(8, 8, 2, PaintChannel.Red, 250);
            model.AddCircle(8, 8, 2, PaintChannel.Red, 250);

            var center = model.Pixels[8 * 16 + 8];
            Assert.That(center.r, Is.EqualTo(255));
            Assert.That(center.g, Is.EqualTo(10));
            Assert.That(center.b, Is.EqualTo(14));
        }

        [Test]
        public void AddCircle_ReportsBoundedDirtyRegion()
        {
            var model = new RgbCanvasModel(1000, 1000);
            model.TryConsumeDirty(out _);

            model.AddCircle(500, 500, 20, PaintChannel.Blue, 10);

            Assert.That(model.TryConsumeDirty(out var dirty), Is.True);
            Assert.That(dirty, Is.EqualTo(new RectInt(480, 480, 41, 41)));
            Assert.That(model.TryConsumeDirty(out _), Is.False);
        }
    }
}
