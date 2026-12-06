using System;
namespace RGBPixelCanvas.Painting
{
    public sealed class PaintCadence
    {
        private readonly double interval;
        private double remainder;
        public PaintCadence(double frequency)
        {
            if (frequency <= 0 || double.IsNaN(frequency) || double.IsInfinity(frequency))
                throw new ArgumentOutOfRangeException(nameof(frequency));
            interval = 1 / frequency;
        }
        public void Reset() => remainder = 0;
        public int Advance(double seconds)
        {
            if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            remainder += seconds;
            int count = (int)Math.Floor((remainder + 1e-9) / interval);
            remainder = Math.Max(0, remainder - count * interval);
            return count;
        }
    }
}
