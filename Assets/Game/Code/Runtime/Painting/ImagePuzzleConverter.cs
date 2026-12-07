using System;
using UnityEngine;

namespace RGBPixelCanvas.Painting
{
    public static class ImagePuzzleConverter
    {
        // Area averaging avoids picking one arbitrary source pixel when downsampling a photo.
        // Coordinates use Unity's bottom-left origin. Transparent pixels are composited on white.
        public static PuzzleDefinition Convert(Color32[] pixels, int sourceWidth, int sourceHeight,
            int width, int height, float horizontal = .5f, float vertical = .5f)
        {
            if (sourceWidth < 1 || sourceHeight < 1 || pixels == null || pixels.Length != (long)sourceWidth * sourceHeight)
                throw new ArgumentException("Invalid source");
            if (width < 1 || height < 1 || width > PuzzleDefinition.CreationLimit || height > PuzzleDefinition.CreationLimit)
                throw new ArgumentOutOfRangeException(nameof(width));
            if (float.IsNaN(horizontal) || float.IsNaN(vertical)) throw new ArgumentException("Invalid crop");
            double cropWidth = Math.Min(sourceWidth, sourceHeight * (double)width / height);
            double cropHeight = Math.Min(sourceHeight, sourceWidth * (double)height / width);
            double left = (sourceWidth - cropWidth) * Mathf.Clamp01(horizontal);
            double bottom = (sourceHeight - cropHeight) * Mathf.Clamp01(vertical);
            var rgb = new byte[width * height * 3];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                double x0 = left + x * cropWidth / width, x1 = left + (x+1) * cropWidth / width;
                double y0 = bottom + y * cropHeight / height, y1 = bottom + (y+1) * cropHeight / height;
                double r = 0, g = 0, b = 0, total = 0;
                for (int sy = (int)y0; sy < Math.Min(sourceHeight, (int)Math.Ceiling(y1)); sy++)
                for (int sx = (int)x0; sx < Math.Min(sourceWidth, (int)Math.Ceiling(x1)); sx++)
                {
                    double weight = (Math.Min(sx+1, x1)-Math.Max(sx, x0)) * (Math.Min(sy+1, y1)-Math.Max(sy, y0));
                    var c = pixels[sy * sourceWidth + sx]; double alpha = c.a / 255.0;
                    r += (c.r * alpha + 255 * (1-alpha)) * weight;
                    g += (c.g * alpha + 255 * (1-alpha)) * weight;
                    b += (c.b * alpha + 255 * (1-alpha)) * weight; total += weight;
                }
                int i = (y * width + x)*3;
                rgb[i] = (byte)Math.Round(r / total * 100 / 255, MidpointRounding.AwayFromZero);
                rgb[i+1] = (byte)Math.Round(g / total * 100 / 255, MidpointRounding.AwayFromZero);
                rgb[i+2] = (byte)Math.Round(b / total * 100 / 255, MidpointRounding.AwayFromZero);
            }
            return new PuzzleDefinition(width, height, rgb);
        }
    }
}
