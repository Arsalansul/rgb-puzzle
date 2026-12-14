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
        private GameProgress Sample() => new GameProgress(new PuzzleDefinition(1, 1, new byte[] { 12, 34, 56 })) { channels = new[] { 1, 50, 100 } };
        [Test] public void WebImportMergesBuildsAndNeverOverwritesNewProgress()
        {
            string first = Path.Combine(directory, Guid.NewGuid().ToString("N"));
            string second = Path.Combine(directory, Guid.NewGuid().ToString("N"));
            var old = new ProgressRepository(Path.Combine(first, "progress-v2.json"));
            var next = new ProgressRepository(Path.Combine(second, "progress-v2.json"));
            var stable = new ProgressRepository(Path.Combine(directory, "stable", "progress-v2.json"));
            var original = Sample();
            old.Save(original);
            old.Save(original);
            File.WriteAllText(Path.Combine(first, "sessions", original.SessionId + ".rgb"), "broken");
            next.Save(Sample());

            stable.ImportWebSessions(directory);
            Assert.That(stable.ListSessions().Count, Is.EqualTo(2));
            Assert.That(stable.TryLoadSession(original.SessionId, out var recovered), Is.True);
            recovered.channels[0] = 77;
            stable.Save(recovered);
            stable.ImportWebSessions(directory);
            Assert.That(stable.TryLoad(out var current), Is.True);
            Assert.That(current.channels[0], Is.EqualTo(77));
            Assert.That(old.TryLoad(out var untouched), Is.True);
            Assert.That(untouched.channels[0], Is.EqualTo(1));
        }

        [Test] public void RoundTripPreservesTargetAndAllChannels()
        {
            var repository = new ProgressRepository(Path.Combine(directory, "save.json"));
            repository.Save(Sample());
            Assert.That(repository.TryLoad(out var result), Is.True);
            Assert.That(result.channels, Is.EqualTo(new[] { 1, 50, 100 }));
            Assert.That(result.Puzzle.Target.ToArray(), Is.EqualTo(new byte[] { 12, 34, 56 }));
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
