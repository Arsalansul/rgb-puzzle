using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using RGBPixelCanvas.Painting;

namespace RGBPixelCanvas.Tests
{
    public sealed class ImagePuzzleTests
    {
        [Test] public void AverageAndQuantizationProduceReachableTarget()
        {
            var puzzle = ImagePuzzleConverter.Convert(new[] { new Color32(0,0,0,255), new Color32(255,255,255,255) }, 2,1,1,1);
            Assert.That(puzzle.Target.ToArray(), Is.EqualTo(new byte[] {50,50,50}));
        }
        [Test] public void CropSelectsLeftOrRightWithoutStretching()
        {
            var pixels = new[] { new Color32(255,0,0,255), new Color32(0,0,255,255) };
            Assert.That(ImagePuzzleConverter.Convert(pixels,2,1,1,1,0).Target.ToArray(), Is.EqualTo(new byte[] {100,0,0}));
            Assert.That(ImagePuzzleConverter.Convert(pixels,2,1,1,1,1).Target.ToArray(), Is.EqualTo(new byte[] {0,0,100}));
        }
        [Test] public void TransparentPixelsCompositeOnWhite()
        { Assert.That(ImagePuzzleConverter.Convert(new[] {new Color32(0,0,0,0)},1,1,1,1).Target.ToArray(), Is.EqualTo(new byte[] {100,100,100})); }
        [TestCase(0,10)] [TestCase(129,10)] [TestCase(10,-1)]
        public void InvalidCreationSizeRejected(int w,int h)
        { Assert.Throws<ArgumentOutOfRangeException>(() => ImagePuzzleConverter.Convert(new[] {new Color32()},1,1,w,h)); }
        [Test] public void IdDependsOnContentAndDimensionsAndContentIsImmutable()
        {
            var data = new byte[] {10,20,30,40,50,60}; var a = new PuzzleDefinition(2,1,data);
            Assert.That(a.Id, Is.EqualTo(new PuzzleDefinition(2,1,data).Id));
            Assert.That(a.Id, Is.Not.EqualTo(new PuzzleDefinition(1,2,data).Id));
            data[0] = 100; Assert.That(a.Target[0], Is.EqualTo(10));
        }
        [Test] public void AllPercentValuesRoundTripThroughDisplayBytes()
        {
            for (byte value = 0; value <= 100; value++)
            { Color32 c = new Color(value/100f,0,0,1); Assert.That(PuzzleDefinition.Quantize(c.r), Is.EqualTo(value)); }
        }
        [Test] public void InvalidAndOversizedImageHeadersRejected()
        {
            Assert.Throws<InvalidDataException>(() => LocalImageLoader.ValidateHeader(new byte[24]));
            var png = new byte[24]; new byte[] {137,80,78,71,13,10,26,10}.CopyTo(png,0);
            png[16] = 127; png[23] = 1;
            Assert.Throws<InvalidDataException>(() => LocalImageLoader.ValidateHeader(png));
        }
        [Test] public void LegacySaveMigratesWithoutDeletingOriginal()
        {
            string dir = Path.Combine(Path.GetTempPath(), "rgb-migrate-"+Guid.NewGuid()); Directory.CreateDirectory(dir);
            try
            {
                string old = Path.Combine(dir,"progress-v1.json");
                File.WriteAllText(old,"{\"version\":1,\"width\":1,\"height\":1,\"reference\":[{\"r\":255,\"g\":128,\"b\":0,\"a\":255}],\"channels\":[10,20,30]}");
                var repo = new ProgressRepository(Path.Combine(dir,"progress-v2.json"));
                Assert.That(repo.TryLoad(out var progress), Is.True);
                Assert.That(progress.Puzzle.Target.ToArray(), Is.EqualTo(new byte[] {100,50,0}));
                repo.Save(progress); Assert.That(File.Exists(old), Is.True);
                Assert.That(repo.TryLoad(out var restored), Is.True); Assert.That(restored.channels, Is.EqualTo(progress.channels));
                Assert.That(restored.SessionId, Is.EqualTo(progress.SessionId));
                progress.channels[0] = 99; repo.Save(progress);
                File.WriteAllText(Path.Combine(dir,"sessions",progress.SessionId+".rgb"),"broken");
                Assert.That(repo.TryLoad(out restored), Is.True); Assert.That(restored.channels[0], Is.EqualTo(10));
            }
            finally { Directory.Delete(dir,true); }
        }
    }
}
