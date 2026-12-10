using NUnit.Framework;
using RGBPixelCanvas.Painting;
using RGBPixelCanvas.Canvas;

namespace RGBPixelCanvas.Tests
{
    public sealed class EyedropperTests
    {
        [Test] public void CaptureUsesExactCanvasChannelsWithoutPainting()
        {
            var model=new RgbCanvasModel(2,1,100);var commands=new LocalPaintProcessor(model,0);
            commands.Execute(new PaintStrokeCommand(1,0,1,0,new MixedColor(17,63,99)));
            var colors=new MixedPalette();var tool=new EyedropperTool(colors);tool.Toggle();tool.Capture(model,1,0);
            Assert.That(colors.Active.R,Is.EqualTo(17));Assert.That(colors.Active.G,Is.EqualTo(63));Assert.That(colors.Active.B,Is.EqualTo(99));
            Assert.That(colors.Enabled,Is.True);Assert.That(tool.IsPicking,Is.False);
            Assert.That(model.GetChannel(0,0,PaintChannel.Red),Is.Zero);
            Assert.That(model.GetChannel(1,0,PaintChannel.Blue),Is.EqualTo(99));
        }
        [Test] public void CancelKeepsSavedColorAndPreviousMode()
        {
            var colors=new MixedPalette();colors.SetActive(new MixedColor(10,20,30));
            var tool=new EyedropperTool(colors);tool.Toggle();tool.Cancel();tool.Capture(new RgbCanvasModel(1,1,100),0,0);
            Assert.That(colors.Active.R,Is.EqualTo(10));Assert.That(colors.Enabled,Is.False);Assert.That(tool.IsPicking,Is.False);
        }
        [Test] public void SavedColorSelectionCancelsPicking()
        {
            var colors=new MixedPalette();var tool=new EyedropperTool(colors);tool.Toggle();tool.SelectColor();
            Assert.That(tool.IsPicking,Is.False);Assert.That(colors.Enabled,Is.True);
        }
        [Test] public void BlackPixelCanReplaceSavedColor()
        {
            var colors=new MixedPalette();colors.SetActive(new MixedColor(100,100,100));
            var tool=new EyedropperTool(colors);tool.Toggle();tool.Capture(new RgbCanvasModel(1,1,100),0,0);
            Assert.That(colors.Active.R,Is.Zero);Assert.That(colors.Active.G,Is.Zero);Assert.That(colors.Active.B,Is.Zero);
        }
    }
}
