using System;

namespace RGBPixelCanvas.Audio
{
    public static class MusicPlaybackRules
    {
        public static int NextTrack(int count, int previous, Random random)
        {
            if (count < 1) return -1;
            if (count == 1) return 0;
            if (previous < 0 || previous >= count) return random.Next(count);
            int next = random.Next(count - 1);
            return next >= previous ? next + 1 : next;
        }

        public static double Overlap(double outgoingLength, double incomingLength, double requested)
            => Math.Max(0, Math.Min(requested, Math.Min(outgoingLength, incomingLength) * .25));

        // Equal-power fades avoid a perceived dip between unrelated tracks.
        public static float Gain(double now, double start, double end, double fadeIn, double fadeOut)
        {
            if (now < start || now >= end) return 0;
            double incoming = fadeIn > 0 ? Math.Min(1, (now - start) / fadeIn) : 1;
            double outgoing = fadeOut > 0 ? Math.Min(1, (end - now) / fadeOut) : 1;
            return (float)Math.Sin(Math.Min(incoming, outgoing) * Math.PI * .5);
        }
    }
}
