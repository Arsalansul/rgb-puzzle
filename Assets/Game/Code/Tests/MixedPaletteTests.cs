using System;
using System.IO;
using System.IO.Compression;
using NUnit.Framework;
using RGBPixelCanvas.Painting;
using RGBPixelCanvas.Canvas;

namespace RGBPixelCanvas.Tests
{
    public sealed class MixedPaletteTests
    {
        [Test] public void EmptySlotStoresAndFilledSlotRecallsWithoutOverwriting()
        {
            var p=new MixedPalette(); p.SetActive(new MixedColor(12,34,56)); p.SelectSlot(0);
            p.SetActive(new MixedColor(80,90,100)); p.SelectSlot(0);
            Assert.That(p.Active.R,Is.EqualTo(12)); Assert.That(p.GetSlot(0).Value.B,Is.EqualTo(56));
        }
        [Test] public void ExplicitStoreReplacesOnlyChosenSlot()
        {
            var p=new MixedPalette(); p.Store(0); p.Store(1); p.SetActive(new MixedColor(100,50,0)); p.Store(0);
            Assert.That(p.GetSlot(0).Value.R,Is.EqualTo(100)); Assert.That(p.GetSlot(1).Value.R,Is.Zero);
            Assert.That(p.GetSlot(2).HasValue,Is.False);
        }
        [TestCase(-1)] [TestCase(101)] public void InvalidMixRejected(int value)
        { Assert.Throws<ArgumentOutOfRangeException>(()=>new MixedColor(value,0,0)); }
        [Test] public void ReplacementIsExactAndRepeatIsIdempotent()
        {
            var model=new RgbCanvasModel(2,1,100); var processor=new LocalPaintProcessor(model,0); int changes=0;
            processor.Changed+=_=>changes++;
            var command=new PaintStrokeCommand(0,0,0,0,new MixedColor(12,34,56));
            processor.Execute(command);processor.Execute(command);
            Assert.That(model.Channels.ToArray(),Is.EqualTo(new ushort[]{12,34,56,0,0,0}));Assert.That(changes,Is.EqualTo(1));
            processor.Execute(new PaintStrokeCommand(0,0,0,0,default(MixedColor)));
            Assert.That(model.GetChannel(0,0,PaintChannel.Red),Is.Zero);
        }
        [Test] public void ChannelAdjustmentStillWorksAfterMixedStroke()
        {
            var model=new RgbCanvasModel(3,1,100);var p=new LocalPaintProcessor(model,0);
            p.Execute(new PaintStrokeCommand(0,0,2,0,new MixedColor(20,30,40)));
            p.Execute(new PaintStrokeCommand(1,0,1,0,1,PaintChannel.Red,-1));
            Assert.That(model.GetChannel(1,0,PaintChannel.Red),Is.EqualTo(19));
            Assert.That(model.GetChannel(2,0,PaintChannel.Blue),Is.EqualTo(40));
        }
        [TestCase(false)] [TestCase(true)] public void PaletteRoundTripsAndOldSessionLoadsWithEmptySlots(bool legacy)
        {
            string dir=Path.Combine(Path.GetTempPath(),"rgb-palette-test-"+Guid.NewGuid());
            try
            {
                var repo=new ProgressRepository(Path.Combine(dir,"progress-v2.json"));
                var p=new GameProgress(new PuzzleDefinition(1,1,new byte[]{1,2,3}));p.channels[0]=77;
                p.Palette.SetEnabled(true);p.Palette.SetActive(new MixedColor(23,45,67));p.Palette.Store(2);repo.Save(p);
                if(legacy)
                    using(var w=new BinaryWriter(new GZipStream(File.Create(Path.Combine(dir,"sessions",p.SessionId+".rgb")),CompressionMode.Compress)))
                    {
                        w.Write(2);for(int i=0;i<64;i+=2)w.Write(Convert.ToByte(p.Puzzle.Id.Substring(i,2),16));
                        foreach(int c in p.channels)w.Write((byte)c);
                    }
                Assert.That(repo.TryLoad(out var restored),Is.True);Assert.That(restored.channels[0],Is.EqualTo(77));
                Assert.That(restored.Palette.Enabled,Is.EqualTo(!legacy));
                Assert.That(restored.Palette.GetSlot(2).HasValue,Is.EqualTo(!legacy));
                if(!legacy)Assert.That(restored.Palette.GetSlot(2).Value.G,Is.EqualTo(45));
                Assert.That(repo.ListSessions().Count,Is.EqualTo(1));
            }
            finally { if(Directory.Exists(dir))Directory.Delete(dir,true); }
        }
        [Test] public void CorruptedPaletteRecoversPreviousSnapshot()
        {
            string dir=Path.Combine(Path.GetTempPath(),"rgb-palette-test-"+Guid.NewGuid());
            try
            {
                var repo=new ProgressRepository(Path.Combine(dir,"progress-v2.json"));
                var p=new GameProgress(new PuzzleDefinition(1,1,new byte[]{1,2,3}));
                p.Palette.SetActive(new MixedColor(12,34,56));p.Palette.Store(0);repo.Save(p);
                p.Palette.SetActive(new MixedColor(99,99,99));p.Palette.Store(0);repo.Save(p);
                File.WriteAllText(Path.Combine(dir,"sessions",p.SessionId+".rgb"),"broken");
                Assert.That(repo.TryLoadSession(p.SessionId,out var restored),Is.True);
                Assert.That(restored.Palette.GetSlot(0).Value.R,Is.EqualTo(12));
            }
            finally { if(Directory.Exists(dir))Directory.Delete(dir,true); }
        }
        [Test] public void SeparateSessionsDoNotSharePaletteState()
        {
            var puzzle=new PuzzleDefinition(1,1,new byte[]{1,2,3});
            var a=new GameProgress(puzzle);var b=new GameProgress(puzzle);
            a.Palette.SetActive(new MixedColor(100,0,0));a.Palette.Store(0);
            Assert.That(b.Palette.Active.R,Is.Zero);Assert.That(b.Palette.GetSlot(0).HasValue,Is.False);
        }
    }
}
