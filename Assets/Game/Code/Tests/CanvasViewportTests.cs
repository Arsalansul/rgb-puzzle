using System;
using NUnit.Framework;
using RGBPixelCanvas.Canvas;
using RGBPixelCanvas.Painting;

namespace RGBPixelCanvas.Tests
{
    public sealed class CanvasViewportTests
    {
        [Test]
        public void Zoom_KeepsPixelUnderPointer()
        {
            var view = new CanvasViewport(64);
            view.TryGetPixel(.123, -.217, 1000, 1000, out int x, out int y);
            view.ZoomAt(8, .123, -.217);
            view.TryGetPixel(.123, -.217, 1000, 1000, out int zoomX, out int zoomY);
            Assert.That((zoomX, zoomY), Is.EqualTo((x, y)));
        }
        [Test]
        public void Pan_IsClampedAndZoomOutRestoresFullCanvas()
        {
            var view = new CanvasViewport(64);
            view.ZoomAt(4, 0, 0); view.PanBy(100, -100);
            Assert.That(view.X, Is.EqualTo(1.5)); Assert.That(view.Y, Is.EqualTo(-1.5));
            view.ZoomAt(.001, 0, 0);
            Assert.That(view.Zoom, Is.EqualTo(1)); Assert.That(view.X, Is.Zero); Assert.That(view.Y, Is.Zero);
        }
        [Test]
        public void PixelMapping_UsesPanAndRejectsOutsideViewport()
        {
            var view = new CanvasViewport(8);
            view.ZoomAt(2, 0, 0); view.PanBy(.2, -.2);
            Assert.That(view.TryGetPixel(0, 0, 1000, 1000, out int x, out int y), Is.True);
            Assert.That((x, y), Is.EqualTo((400, 600)));
            Assert.That(view.TryGetPixel(.5, 0, 1000, 1000, out _, out _), Is.False);
            Assert.That(view.TryGetPixel(-.501, 0, 1000, 1000, out _, out _), Is.False);
        }
        [Test]
        public void Zoom_IsBoundedAndRejectsInvalidInput()
        {
            var view = new CanvasViewport(8);
            view.ZoomAt(1000, 0, 0); Assert.That(view.Zoom, Is.EqualTo(8));
            Assert.Throws<ArgumentOutOfRangeException>(() => view.ZoomAt(double.NaN, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => view.PanBy(double.PositiveInfinity, 0));
        }
        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(5)]
        public void SquareClick_PaintsExactlySizeSquaredPixels(int size)
        {
            var model = new RgbCanvasModel(16, 16);
            var processor = new LocalPaintProcessor(model, 1);
            processor.BeginStroke();
            processor.Execute(new PaintStrokeCommand(8, 8, 8, 8, size, PaintChannel.Red, 100));
            processor.EndStroke();
            int count = 0;
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
                if (model.GetChannel(x, y, PaintChannel.Red) == 100) count++;
            Assert.That(count, Is.EqualTo(size * size));
            processor.Undo(); Assert.That(model.GetChannel(8, 8, PaintChannel.Red), Is.Zero);
        }
        [Test]
        public void DiagonalSinglePixelStroke_IsContinuousAndOnePixelWide()
        {
            var model = new RgbCanvasModel(16, 16);
            var processor = new LocalPaintProcessor(model, 0);
            processor.Execute(new PaintStrokeCommand(1, 1, 14, 14, 1, PaintChannel.Blue, 100));
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
                Assert.That(model.GetChannel(x, y, PaintChannel.Blue), Is.EqualTo(x == y && x >= 1 && x <= 14 ? 100 : 0));
        }
        [Test]
        public void EdgeSquare_ClipsDirtyRegionAndDoesNotPaintTwice()
        {
            var model = new RgbCanvasModel(8, 8);
            var processor = new LocalPaintProcessor(model, 0);
            PixelRegion dirty = default; processor.Changed += region => dirty = region;
            processor.Execute(new PaintStrokeCommand(0, 0, 7, 0, 3, PaintChannel.Red, 100));
            Assert.That((dirty.X, dirty.Y, dirty.Width, dirty.Height), Is.EqualTo((0, 0, 8, 2)));
            for (int x = 0; x < 8; x++)
            {
                Assert.That(model.GetChannel(x, 0, PaintChannel.Red), Is.EqualTo(100));
                Assert.That(model.GetChannel(x, 1, PaintChannel.Red), Is.EqualTo(100));
                Assert.That(model.GetChannel(x, 2, PaintChannel.Red), Is.Zero);
            }
        }
    }
}
