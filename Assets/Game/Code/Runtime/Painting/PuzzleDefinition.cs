using System;
using System.Security.Cryptography;
using UnityEngine;

namespace RGBPixelCanvas.Painting
{
    // Immutable content; sessions refer to its content-derived ID, never a local image path.
    public sealed class PuzzleDefinition
    {
        public const int Maximum = 100;
        public const int CreationLimit = 128;
        private readonly byte[] target;
        public string Id { get; }
        public int Width { get; }
        public int Height { get; }
        public ReadOnlySpan<byte> Target => target;
        public PuzzleDefinition(int width, int height, byte[] rgb)
        {
            if (width < 1 || height < 1 || width > 2048 || height > 2048 || rgb == null || rgb.Length != width * height * 3)
                throw new ArgumentException("Invalid puzzle dimensions");
            foreach (byte value in rgb) if (value > Maximum) throw new ArgumentException("Invalid target channel");
            Width = width; Height = height; target = (byte[])rgb.Clone();
            using (var hash = SHA256.Create())
            {
                var data = new byte[target.Length + 8];
                for (int i = 0; i < 4; i++) { data[i] = (byte)(width >> (i * 8)); data[4 + i] = (byte)(height >> (i * 8)); }
                Array.Copy(target, 0, data, 8, target.Length);
                Id = BitConverter.ToString(hash.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
            }
        }
        public Color[] DisplayColors()
        {
            var colors = new Color[Width * Height];
            for (int i = 0; i < colors.Length; i++) colors[i] = new Color(target[i*3]/100f, target[i*3+1]/100f, target[i*3+2]/100f, 1);
            return colors;
        }
        public static PuzzleDefinition FromColors(int width, int height, Color32[] colors)
        {
            if (width < 1 || height < 1 || width > 2048 || height > 2048 || colors == null || colors.Length != width * height) throw new ArgumentException("Invalid pixels");
            var bytes = new byte[colors.Length * 3];
            for (int i = 0; i < colors.Length; i++)
            { bytes[i*3] = Quantize(colors[i].r); bytes[i*3+1] = Quantize(colors[i].g); bytes[i*3+2] = Quantize(colors[i].b); }
            return new PuzzleDefinition(width, height, bytes);
        }
        public static byte Quantize(byte value) => (byte)((value * 100 + 127) / 255);
    }
}
