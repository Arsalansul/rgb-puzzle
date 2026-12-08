using System;
using UnityEngine;

namespace RGBPixelCanvas.Painting
{
    public static class ImageRotation
    {
        // Unity pixel arrays start at the bottom-left. Quarter turns preserve every channel exactly.
        public static Color32[] QuarterTurn(Color32[] pixels, int width, int height, bool clockwise)
        {
            if (pixels == null || width < 1 || height < 1 || (long)width * height != pixels.Length)
                throw new ArgumentException("Invalid image dimensions or pixels");
            var result = new Color32[pixels.Length];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int dx = clockwise ? y : height - 1 - y;
                    int dy = clockwise ? width - 1 - x : x;
                    result[dy * height + dx] = pixels[y * width + x];
                }
            return result;
        }
    }
}
