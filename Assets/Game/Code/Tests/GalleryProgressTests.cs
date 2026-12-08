using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RGBPixelCanvas.Painting;

namespace RGBPixelCanvas.Tests
{
    public sealed class GalleryProgressTests
    {
        private string directory;
        private ProgressRepository repository;
        [SetUp] public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "rgb-gallery-test-" + Guid.NewGuid());
            repository = new ProgressRepository(Path.Combine(directory, "progress-v2.json"));
        }
        [TearDown] public void TearDown() { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        private static GameProgress Sample(byte red = 100) => new GameProgress(new PuzzleDefinition(2, 1, new byte[] { red, 0, 0, 0, 0, 0 }));
        [Test] public void EmptyLibraryIsEmpty() => Assert.That(repository.ListSessions(), Is.Empty);
        [Test] public void EachPuzzleCanResumeIndependentlyWithoutChangingContinue()
        {
            var a = Sample(); a.channels[0] = 17; repository.Save(a);
            var b = Sample(50); b.channels[0] = 29; repository.Save(b);
            Assert.That(repository.ListSessions().Count, Is.EqualTo(2));
            Assert.That(repository.TryLoadSession(a.SessionId, out var loaded), Is.True);
            Assert.That(loaded.channels[0], Is.EqualTo(17));
            Assert.That(repository.TryLoad(out var last), Is.True);
            Assert.That(last.SessionId, Is.EqualTo(b.SessionId));
        }
        [Test] public void RepeatedSaveDoesNotCreateDuplicateLibraryEntries()
        {
            var a = Sample(); repository.Save(a); a.channels[0] = 33; repository.Save(a);
            Assert.That(repository.ListSessions().Count, Is.EqualTo(1));
        }
        [Test] public void RestartPreservesOldSessionAndContentIdentity()
        {
            var a = Sample(); a.channels[0] = 100; repository.Save(a);
            var b = new GameProgress(a.Puzzle); repository.Save(b);
            Assert.That(repository.ListSessions().Select(s => s.PuzzleId).Distinct().Count(), Is.EqualTo(1));
            Assert.That(repository.TryLoadSession(a.SessionId, out var old), Is.True);
            Assert.That(old.channels[0], Is.EqualTo(100));
            Assert.That(b.channels[0], Is.Zero);
        }
        [Test] public void CorruptSessionRecoversBackupAndRemainsListed()
        {
            var a = Sample(); a.channels[0] = 12; repository.Save(a); a.channels[0] = 37; repository.Save(a);
            File.WriteAllText(Path.Combine(directory, "sessions", a.SessionId + ".rgb"), "broken");
            Assert.That(repository.ListSessions().Count, Is.EqualTo(1));
            Assert.That(repository.TryLoadSession(a.SessionId, out var old), Is.True);
            Assert.That(old.channels[0], Is.EqualTo(12));
        }
        [Test] public void MissingPrimaryCanStillFindBackup()
        {
            var a = Sample(); repository.Save(a); repository.Save(a);
            File.Delete(Path.Combine(directory, "sessions", a.SessionId + ".rgb"));
            Assert.That(repository.ListSessions().Count, Is.EqualTo(1));
        }
        [TestCase("../outside")]
        [TestCase("")]
        public void InvalidSessionIdCannotEscapeSaveFolder(string id) => Assert.That(repository.TryLoadSession(id, out _), Is.False);
        [Test] public void BlackBackgroundDoesNotGiveFreeProgress()
        {
            var a = Sample(); var measure = PuzzleCompletion.Measure(a);
            Assert.That(measure.Percent, Is.Zero); Assert.That(measure.RequiredPixels, Is.EqualTo(1));
            a.channels[0] = 100; Assert.That(PuzzleCompletion.Measure(a).IsComplete, Is.True);
            a.channels[3] = 1; Assert.That(PuzzleCompletion.Measure(a).IsComplete, Is.False);
        }
        [Test] public void OvershootingTargetNeverCountsAsComplete()
        {
            var a = Sample(50); a.channels[0] = 51;
            Assert.That(PuzzleCompletion.Measure(a).IsComplete, Is.False);
        }
        [Test] public void ExistingV2SessionNeedsNoNewIndex()
        {
            var a = Sample(); repository.Save(a);
            File.Delete(Path.Combine(directory, "progress-v2.json"));
            Assert.That(repository.ListSessions().Single().SessionId, Is.EqualTo(a.SessionId));
        }
    }
}
