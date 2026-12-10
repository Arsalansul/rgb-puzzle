using System;

namespace RGBPixelCanvas.Canvas
{
    public enum PaintChannel : byte { Red, Green, Blue }

    public readonly struct PixelRegion
    {
        public readonly int X, Y, Width, Height;
        public bool IsEmpty => Width <= 0 || Height <= 0;
        public PixelRegion(int x, int y, int width, int height)
        { X = x; Y = y; Width = width; Height = height; }
        public PixelRegion Union(PixelRegion other)
        {
            if (IsEmpty) return other;
            if (other.IsEmpty) return this;
            int x = Math.Min(X, other.X), y = Math.Min(Y, other.Y);
            return new PixelRegion(x, y, Math.Max(X + Width, other.X + other.Width) - x,
                Math.Max(Y + Height, other.Y + other.Height) - y);
        }
    }

    public sealed class RgbCanvasModel
    {
        private readonly ushort[] channels;
        private readonly byte[] painted;
        public ReadOnlySpan<byte> Painted => painted;
        public int Width { get; }
        public int Height { get; }
        public ushort Maximum { get; }
        public ReadOnlySpan<ushort> Channels => channels;

        public RgbCanvasModel(int width, int height, ushort maximum = ushort.MaxValue)
        {
            if (width <= 0 || height <= 0 || maximum == 0)
                throw new ArgumentOutOfRangeException(nameof(width));
            Width = width; Height = height; Maximum = maximum;
            channels = new ushort[checked(width * height * 3)];
            painted = new byte[(width * height + 7) / 8];
        }
        public bool WasPainted(int x, int y)
        {
            ValidatePoint(x, y);
            int i = y * Width + x;
            return (painted[i / 8] & (1 << (i % 8))) != 0;
        }
        internal bool MarkPainted(int x, int y)
        {
            int i = y * Width + x;
            byte mask = (byte)(1 << (i % 8));
            bool changed = (painted[i / 8] & mask) == 0;
            painted[i / 8] |= mask;
            return changed;
        }
        internal void RestorePainted(byte[] snapshot)
        {
            if (snapshot == null || snapshot.Length != painted.Length) throw new ArgumentException("Invalid painted mask");
            Array.Copy(snapshot, painted, painted.Length);
            // Pre-v4 sessions have no stroke history; non-black paint is the reliable evidence.
            for (int i = 0; i < Width * Height; i++)
                if (channels[i * 3] != 0 || channels[i * 3 + 1] != 0 || channels[i * 3 + 2] != 0)
                    painted[i / 8] |= (byte)(1 << (i % 8));
        }
        public ushort GetChannel(int x, int y, PaintChannel channel)
        {
            ValidatePoint(x, y); ValidateChannel(channel);
            return channels[(y * Width + x) * 3 + (int)channel];
        }
        internal bool Add(int x, int y, PaintChannel channel, int amount)
        {
            int index = (y * Width + x) * 3 + (int)channel;
            ushort next = (ushort)Math.Max(0, Math.Min(Maximum, (long)channels[index] + amount));
            if (next == channels[index]) return false;
            channels[index] = next;
            return true;
        }
        internal ushort[] Capture() => (ushort[])channels.Clone();
        internal bool SetRgb(int x, int y, int r, int g, int b)
        {
            int index = (y * Width + x) * 3;
            bool changed = channels[index] != r || channels[index + 1] != g || channels[index + 2] != b;
            channels[index] = (ushort)r; channels[index + 1] = (ushort)g; channels[index + 2] = (ushort)b;
            return changed;
        }
        internal void Restore(ushort[] snapshot) => Array.Copy(snapshot, channels, channels.Length);
        internal void ValidatePoint(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height)
                throw new ArgumentOutOfRangeException(nameof(x));
        }
        internal static void ValidateChannel(PaintChannel channel)
        {
            if (channel > PaintChannel.Blue) throw new ArgumentOutOfRangeException(nameof(channel));
        }
    }
}
