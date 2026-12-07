using System;
using System.IO;
using NUnit.Framework;
using RGBPixelCanvas.Painting;
using UnityEngine;

namespace RGBPixelCanvas.Tests
{
    public sealed class ProgressRepositoryTests
    {
        private string directory;
        [SetUp] public void SetUp() => directory = Path.Combine(Path.GetTempPath(), "rgb-save-test-" + Guid.NewGuid());
        [TearDown] public void TearDown() { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        private GameProgress Sample() => new GameProgress { width = 1, height = 1, reference = new[] { new Color32(12, 34, 56, 255) }, channels = new[] { 1, 50, 100 } };
        [Test] public void RoundTripPreservesTargetAndAllChannels()
        {
            var repository = new ProgressRepository(Path.Combine(directory, "save.json"));
            repository.Save(Sample());
            Assert.That(repository.TryLoad(out var result), Is.True);
            Assert.That(result.channels, Is.EqualTo(new[] { 1, 50, 100 }));
            Assert.That(result.reference[0], Is.EqualTo(new Color32(12, 34, 56, 255)));
            Assert.That(result.CreateModel().Maximum, Is.EqualTo(100));
        }
        [Test] public void CorruptPrimaryRecoversPreviousValidSave()
        {
            string path = Path.Combine(directory, "save.json"); var repository = new ProgressRepository(path);
            repository.Save(Sample()); var next = Sample(); next.channels[0] = 77; repository.Save(next);
            File.WriteAllText(path, "broken");
            Assert.That(repository.TryLoad(out var result), Is.True);
            Assert.That(result.channels[0], Is.EqualTo(1));
        }
        [Test] public void InvalidSaveCannotOverwriteProgress()
        {
            var repository = new ProgressRepository(Path.Combine(directory, "save.json")); repository.Save(Sample());
            var invalid = Sample(); invalid.channels[0] = 101;
            Assert.Throws<ArgumentException>(() => repository.Save(invalid));
            Assert.That(repository.TryLoad(out var result), Is.True);
            Assert.That(result.channels[0], Is.EqualTo(1));
        }
        [Test] public void MissingSaveDisablesContinue() => Assert.That(new ProgressRepository(Path.Combine(directory,"missing")).TryLoad(out _), Is.False);
    }
}
