using System;
using NUnit.Framework;
using RGBPixelCanvas.Canvas;
using RGBPixelCanvas.Painting;

namespace RGBPixelCanvas.Tests
{
    public sealed class RgbCanvasModelTests
    {
        [TestCase(47, 50)]
        [TestCase(53, 50)]
        [TestCase(54, 54)]
        public void EndStroke_SnapsOnlyEndpointAndSelectedChannel(int amount, int expected)
        {
            var model = new RgbCanvasModel(2, 1, 100);
            var puzzle = new PuzzleDefinition(2, 1, new byte[] { 50, 2, 0, 50, 2, 0 });
            var processor = new LocalPaintProcessor(model, 1, puzzle);
            processor.BeginStroke();
            processor.Execute(new PaintStrokeCommand(0, 0, 1, 0, 1, PaintChannel.Red, amount));
            Assert.That(model.GetChannel(1, 0, PaintChannel.Red), Is.EqualTo(amount));
            processor.EndStroke();
            Assert.That(model.GetChannel(1, 0, PaintChannel.Red), Is.EqualTo(expected));
            Assert.That(model.GetChannel(0, 0, PaintChannel.Red), Is.EqualTo(amount));
            Assert.That(model.GetChannel(1, 0, PaintChannel.Green), Is.Zero);
            processor.Undo();
            Assert.That(model.GetChannel(1, 0, PaintChannel.Red), Is.Zero);
        }

        [Test]
        public void Subtraction_ChangesOnlySelectedChannelAndClampsAtZero()
        {
            var model = new RgbCanvasModel(10, 10, 100);
            var processor = new LocalPaintProcessor(model, 0);
            processor.Execute(new PaintStrokeCommand(0, 0, 0, 0, 1, PaintChannel.Red, 3));
            processor.Execute(new PaintStrokeCommand(0, 0, 0, 0, 1, PaintChannel.Green, 5));
            processor.Execute(new PaintStrokeCommand(0, 0, 0, 0, 1, PaintChannel.Red, -1));
            Assert.That(model.GetChannel(0, 0, PaintChannel.Red), Is.EqualTo(2));
            processor.Execute(new PaintStrokeCommand(0, 0, 0, 0, 1, PaintChannel.Red, int.MinValue));
            Assert.That(model.GetChannel(0, 0, PaintChannel.Red), Is.Zero);
            Assert.That(model.GetChannel(0, 0, PaintChannel.Green), Is.EqualTo(5));
        }

        [Test]
        public void Click_AddsExactlyOnceToSelectedChannel()
        {
            var model = new RgbCanvasModel(16, 16);
            var processor = new LocalPaintProcessor(model, 2);
            processor.Execute(new PaintStrokeCommand(8, 8, 8, 8, 2, PaintChannel.Red, 1200));
            Assert.That(model.GetChannel(8, 8, PaintChannel.Red), Is.EqualTo(1200));
            Assert.That(model.GetChannel(8, 8, PaintChannel.Green), Is.Zero);
            Assert.That(model.GetChannel(8, 8, PaintChannel.Blue), Is.Zero);
            Assert.That(model.GetChannel(11, 8, PaintChannel.Red), Is.Zero);
        }

        [Test]
        public void SweptStroke_HasNoGapsOrOverlappingStampDarkening()
        {
            var model = new RgbCanvasModel(32, 16);
            var processor = new LocalPaintProcessor(model, 2);
            processor.Execute(new PaintStrokeCommand(2, 8, 28, 8, 2, PaintChannel.Blue, 100));
            for (int x = 2; x <= 28; x++)
                Assert.That(model.GetChannel(x, 8, PaintChannel.Blue), Is.EqualTo(100), "x=" + x);
        }

        [Test]
        public void Channels_SaturateWithoutOverflowAndMixIndependently()
        {
            var model = new RgbCanvasModel(16, 16, 1000);
            var processor = new LocalPaintProcessor(model, 0);
            processor.Execute(new PaintStrokeCommand(0, 0, 0, 0, 2, PaintChannel.Red, int.MaxValue));
            processor.Execute(new PaintStrokeCommand(0, 0, 0, 0, 2, PaintChannel.Green, 500));
            Assert.That(model.GetChannel(0, 0, PaintChannel.Red), Is.EqualTo(1000));
            Assert.That(model.GetChannel(0, 0, PaintChannel.Green), Is.EqualTo(500));
            Assert.That(model.GetChannel(0, 0, PaintChannel.Blue), Is.Zero);
        }

        [Test]
        public void Undo_RestoresWholeStrokeAndRetainsEarlierStroke()
        {
            var model = new RgbCanvasModel(16, 16);
            var processor = new LocalPaintProcessor(model, 2);
            processor.BeginStroke();
            processor.Execute(new PaintStrokeCommand(8, 8, 8, 8, 2, PaintChannel.Red, 100));
            processor.EndStroke();
            processor.BeginStroke();
            processor.Execute(new PaintStrokeCommand(8, 8, 8, 8, 2, PaintChannel.Green, 300));
            processor.Execute(new PaintStrokeCommand(8, 8, 10, 8, 2, PaintChannel.Green, 300));
            processor.EndStroke();
            Assert.That(processor.Undo(), Is.True);
            Assert.That(model.GetChannel(8, 8, PaintChannel.Red), Is.EqualTo(100));
            Assert.That(model.GetChannel(8, 8, PaintChannel.Green), Is.Zero);
            Assert.That(model.GetChannel(11, 8, PaintChannel.Green), Is.Zero);
            Assert.That(processor.Undo(), Is.True);
            Assert.That(model.GetChannel(8, 8, PaintChannel.Red), Is.Zero);
            Assert.That(processor.Undo(), Is.False);
        }

        [Test]
        public void UndoLimit_DiscardsOldestStrokeAndIgnoresEmptyStroke()
        {
            var model = new RgbCanvasModel(8, 8);
            var processor = new LocalPaintProcessor(model, 1);
            for (int i = 0; i < 2; i++)
            {
                processor.BeginStroke();
                processor.Execute(new PaintStrokeCommand(3, 3, 3, 3, 1, PaintChannel.Red, 100));
                processor.EndStroke();
            }
            processor.BeginStroke(); processor.EndStroke();
            Assert.That(processor.Undo(), Is.True);
            Assert.That(model.GetChannel(3, 3, PaintChannel.Red), Is.EqualTo(100));
            Assert.That(processor.Undo(), Is.False);
        }

        [TestCase(1, 60)]
        [TestCase(50, 60)]
        [TestCase(100, 30)]
        [TestCase(20, 30)]
        [TestCase(20, 60)]
        [TestCase(20, 144)]
        public void HoldingForOneSecond_MatchesSelectedRate(int rate, int frames)
        {
            var cadence = new PaintCadence(rate);
            int impacts = 0;
            for (int i = 0; i < frames; i++) impacts += cadence.Advance(1.0 / frames);
            Assert.That(impacts, Is.EqualTo(rate));
        }

        [Test]
        public void InvalidCommands_DoNotMutateCanvas()
        {
            var model = new RgbCanvasModel(8, 8);
            var processor = new LocalPaintProcessor(model, 0);
            Assert.Throws<ArgumentOutOfRangeException>(() => processor.Execute(default));
            Assert.Throws<ArgumentOutOfRangeException>(() => processor.Execute(
                new PaintStrokeCommand(-1, 0, 3, 3, 1, PaintChannel.Red, 100)));
            Assert.That(model.GetChannel(3, 3, PaintChannel.Red), Is.Zero);
        }
    }
}
