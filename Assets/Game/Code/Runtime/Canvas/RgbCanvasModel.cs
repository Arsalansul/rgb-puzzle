using System;
using UnityEngine;

namespace RGBPixelCanvas.Canvas
{
    public enum PaintChannel : byte { Red, Green, Blue }

    public sealed class RgbCanvasModel
    {
        private readonly Color32[] pixels;
        private RectInt dirty;
        private bool hasDirty;

        public int Width { get; }
        public int Height { get; }
        public ReadOnlySpan<Color32> Pixels => pixels;

        public RgbCanvasModel(int width, int height)
        {
            Width = width;
            Height = height;
            pixels = new Color32[width * height];
            for (var i = 0; i < pixels.Length; i++) pixels[i] = new Color32(9, 10, 14, 255);
            dirty = new RectInt(0, 0, width, height);
            hasDirty = true;
        }

        public void AddCircle(int centerX, int centerY, int radius, PaintChannel channel, byte amount)
        {
            var minX = Mathf.Max(0, centerX - radius);
            var maxX = Mathf.Min(Width - 1, centerX + radius);
            var minY = Mathf.Max(0, centerY - radius);
            var maxY = Mathf.Min(Height - 1, centerY + radius);
            var radiusSquared = radius * radius;

            for (var y = minY; y <= maxY; y++)
            for (var x = minX; x <= maxX; x++)
            {
                var dx = x - centerX;
                var dy = y - centerY;
                if (dx * dx + dy * dy > radiusSquared) continue;
                var index = y * Width + x;
                var pixel = pixels[index];
                switch (channel)
                {
                    case PaintChannel.Red: pixel.r = AddSaturated(pixel.r, amount); break;
                    case PaintChannel.Green: pixel.g = AddSaturated(pixel.g, amount); break;
                    case PaintChannel.Blue: pixel.b = AddSaturated(pixel.b, amount); break;
                }
                pixels[index] = pixel;
            }

            MarkDirty(new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1));
        }

        public bool TryConsumeDirty(out RectInt region)
        {
            region = dirty;
            hasDirty = false;
            dirty = default;
            return region.width > 0 && region.height > 0;
        }

        public Color32[] CopyRegion(RectInt region)
        {
            var copy = new Color32[region.width * region.height];
            for (var row = 0; row < region.height; row++)
                Array.Copy(pixels, (region.y + row) * Width + region.x, copy, row * region.width, region.width);
            return copy;
        }

        private static byte AddSaturated(byte value, byte amount) => (byte)Mathf.Min(255, value + amount);

        private void MarkDirty(RectInt region)
        {
            dirty = hasDirty ? Union(dirty, region) : region;
            hasDirty = true;
        }

        private static RectInt Union(RectInt a, RectInt b)
        {
            var xMin = Mathf.Min(a.xMin, b.xMin);
            var yMin = Mathf.Min(a.yMin, b.yMin);
            var xMax = Mathf.Max(a.xMax, b.xMax);
            var yMax = Mathf.Max(a.yMax, b.yMax);
            return new RectInt(xMin, yMin, xMax - xMin, yMax - yMin);
        }
    }
}
