using System;
using NUnit.Framework;
using RGBPixelCanvas.Audio;

namespace RGBPixelCanvas.Tests
{
    public sealed class MusicPlaybackRulesTests
    {
        [Test] public void RandomPlaylistNeverRepeatsAdjacentTracks()
        {
            var random = new Random(1729);
            int previous = -1;
            var seen = new bool[7];
            for (int i = 0; i < 1000; i++)
            {
                int next = MusicPlaybackRules.NextTrack(7, previous, random);
                Assert.That(next, Is.InRange(0, 6)); Assert.That(next, Is.Not.EqualTo(previous));
                seen[next] = true; previous = next;
            }
            Assert.That(seen, Is.All.True);
        }
        [Test] public void EmptyAndSingleTrackPlaylistsAreHandled()
        {
            Assert.That(MusicPlaybackRules.NextTrack(0, -1, new Random(1)), Is.EqualTo(-1));
            Assert.That(MusicPlaybackRules.NextTrack(1, 0, new Random(1)), Is.Zero);
        }
        [Test] public void OverlapFitsEvenShortClips()
        {
            Assert.That(MusicPlaybackRules.Overlap(100, 120, 3), Is.EqualTo(3));
            Assert.That(MusicPlaybackRules.Overlap(2, 1, 3), Is.EqualTo(.25));
        }
        [Test] public void CrossfadeMaintainsPowerThroughoutOverlap()
        {
            for (int i = 0; i <= 30; i++)
            {
                double now = 7 + i / 10.0;
                float a = MusicPlaybackRules.Gain(now, 0, 10, 0, 3);
                float b = MusicPlaybackRules.Gain(now, 7, 17, 3, 0);
                Assert.That(a * a + b * b, Is.EqualTo(1).Within(.00001));
            }
        }
        [Test] public void ScheduledVoiceIsSilentOutsideItsTimeWindow()
        {
            Assert.That(MusicPlaybackRules.Gain(1, 2, 10, 1, 2), Is.Zero);
            Assert.That(MusicPlaybackRules.Gain(10, 2, 10, 1, 2), Is.Zero);
            Assert.That(MusicPlaybackRules.Gain(5, 2, 10, 1, 2), Is.EqualTo(1));
        }
    }
}
