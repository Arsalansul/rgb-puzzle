using System;
using System.IO;
using System.IO.Compression;
using NUnit.Framework;
using RGBPixelCanvas.Canvas;
using RGBPixelCanvas.Painting;

namespace RGBPixelCanvas.Tests
{
    public sealed class PixelHintTests
    {
        [TestCase(2)] [TestCase(3)] public void OldSessionGetsThreeHintsAndInfersOnlyNonBlackPaint(int version)
        {
            string dir=Path.Combine(Path.GetTempPath(),"rgb-hints-"+Guid.NewGuid());
            try
            {
                var p=new GameProgress(new PuzzleDefinition(2,1,new byte[]{0,0,0,100,0,0}));p.channels[2]=3;
                var repo=new ProgressRepository(Path.Combine(dir,"progress-v2.json"));repo.Save(p);
                using(var w=new BinaryWriter(new GZipStream(File.Create(Path.Combine(dir,"sessions",p.SessionId+".rgb")),CompressionMode.Compress)))
                {
                    w.Write(version);for(int i=0;i<64;i+=2)w.Write(Convert.ToByte(p.Puzzle.Id.Substring(i,2),16));foreach(int c in p.channels)w.Write((byte)c);
                    if(version==3)w.Write(new byte[7]);
                }
                Assert.That(repo.TryLoad(out var restored),Is.True);var m=restored.CreateModel();
                Assert.That(restored.Hints.Remaining,Is.EqualTo(3));Assert.That(m.WasPainted(0,0),Is.True);Assert.That(m.WasPainted(1,0),Is.False);
                Assert.That(restored.Hints.Request(m,restored.Puzzle),Is.EqualTo(PixelHintResult.Found));Assert.That(restored.Hints.ActivePixel,Is.Zero);
            }
            finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        }
        [Test] public void UntouchedPixelsAreNotErrorsAndNoResultIsFree()
        {
            var p=new GameProgress(new PuzzleDefinition(1,1,new byte[]{100,0,0}));var m=p.CreateModel();
            Assert.That(p.Hints.Request(m,p.Puzzle),Is.EqualTo(PixelHintResult.NoErrors));Assert.That(p.Hints.Remaining,Is.EqualTo(3));
            new LocalPaintProcessor(m,0).Execute(new PaintStrokeCommand(0,0,0,0,default(MixedColor)));
            Assert.That(p.Hints.Request(m,p.Puzzle),Is.EqualTo(PixelHintResult.Found));
        }
        [Test] public void SearchUsesTopLeftOrderAndRepeatIsFree()
        {
            var p=new GameProgress(new PuzzleDefinition(2,2,new byte[12]));var m=p.CreateModel();var commands=new LocalPaintProcessor(m,0);
            commands.Execute(new PaintStrokeCommand(0,0,1,1,new MixedColor(1,0,0)));
            Assert.That(p.Hints.Request(m,p.Puzzle),Is.EqualTo(PixelHintResult.Found));Assert.That(p.Hints.ActivePixel,Is.EqualTo(3));
            Assert.That(p.Hints.Request(m,p.Puzzle),Is.EqualTo(PixelHintResult.Repeated));Assert.That(p.Hints.Remaining,Is.EqualTo(2));
            commands.Execute(new PaintStrokeCommand(1,1,1,1,default(MixedColor)));p.Hints.Refresh(m,p.Puzzle);
            Assert.That(p.Hints.ActivePixel,Is.EqualTo(-1));
        }
        [Test] public void ThreeHintsThenExhaustedButCurrentCanBeRepeatedAtZero()
        {
            var p=new GameProgress(new PuzzleDefinition(4,1,new byte[12]));var m=p.CreateModel();var c=new LocalPaintProcessor(m,0);
            c.Execute(new PaintStrokeCommand(0,0,3,0,new MixedColor(0,0,3)));
            for(int x=0;x<3;x++)
            {
                Assert.That(p.Hints.Request(m,p.Puzzle),Is.EqualTo(PixelHintResult.Found));
                Assert.That(p.Hints.Request(m,p.Puzzle),Is.EqualTo(PixelHintResult.Repeated));
                c.Execute(new PaintStrokeCommand(x,0,x,0,default(MixedColor)));p.Hints.Refresh(m,p.Puzzle);
            }
            Assert.That(p.Hints.Request(m,p.Puzzle),Is.EqualTo(PixelHintResult.Exhausted));Assert.That(p.Hints.Remaining,Is.Zero);
        }
        [Test] public void SaveReloadPreservesBudgetActivePixelAndErasedHistory()
        {
            string dir=Path.Combine(Path.GetTempPath(),"rgb-hints-"+Guid.NewGuid());
            try
            {
                var p=new GameProgress(new PuzzleDefinition(2,1,new byte[]{100,0,0,100,0,0}));var m=p.CreateModel();
                new LocalPaintProcessor(m,0).Execute(new PaintStrokeCommand(0,0,0,0,default(MixedColor)));
                p.Hints.Request(m,p.Puzzle);p.Capture(m);var repo=new ProgressRepository(Path.Combine(dir,"progress-v2.json"));repo.Save(p);
                Assert.That(repo.TryLoad(out var restored),Is.True);var loaded=restored.CreateModel();
                Assert.That(restored.Hints.Remaining,Is.EqualTo(2));Assert.That(restored.Hints.Request(loaded,restored.Puzzle),Is.EqualTo(PixelHintResult.Repeated));
                Assert.That(loaded.WasPainted(0,0),Is.True);Assert.That(loaded.WasPainted(1,0),Is.False);Assert.That(repo.ListSessions().Count,Is.EqualTo(1));
            }
            finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        }
    }
}
