using System;
using System.IO;
using UnityEngine;

namespace RGBPixelCanvas.Painting
{
    public static class LocalImageLoader
    {
        public const int MaximumBytes = 20 * 1024 * 1024;
        // Inspect dimensions before invoking a native decoder, including misleading file extensions.
        public static void ValidateHeader(byte[] data)
        {
            int width = 0, height = 0;
            if (data == null || data.Length < 24 || data.Length > MaximumBytes) throw new InvalidDataException("Invalid image size");
            if (data[0] == 137 && data[1] == 80 && data[2] == 78 && data[3] == 71 && data[4] == 13 && data[5] == 10 && data[6] == 26 && data[7] == 10)
            {
                width = Big32(data, 16); height = Big32(data, 20);
            }
            else if (data[0] == 255 && data[1] == 216)
            {
                int p = 2;
                while (p + 4 < data.Length)
                {
                    if (data[p++] != 255) throw new InvalidDataException("Invalid JPEG marker");
                    while (p < data.Length && data[p] == 255) p++;
                    if (p >= data.Length) break;
                    int marker = data[p++];
                    if (marker == 217 || marker == 218) break;
                    if (p + 2 > data.Length) break;
                    int length = data[p] * 256 + data[p+1];
                    if (length < 2 || p + length > data.Length) break;
                    if ((marker >= 192 && marker <= 195) || (marker >= 197 && marker <= 199) || (marker >= 201 && marker <= 203) || (marker >= 205 && marker <= 207))
                    {
                        if (length < 8) break;
                        height = data[p+3]*256 + data[p+4]; width = data[p+5]*256 + data[p+6]; break;
                    }
                    p += length;
                }
            }
            if (width < 1 || height < 1 || width > 8192 || height > 8192 || (long)width * height > 16000000)
                throw new InvalidDataException("Unsupported or oversized image");
        }
        private static int Big32(byte[] data, int offset) => (data[offset]<<24) | (data[offset+1]<<16) | (data[offset+2]<<8) | data[offset+3];
        public static Texture2D Load(string path)
        {
            using (var stream = File.OpenRead(path))
            {
                if (stream.Length > MaximumBytes) throw new InvalidDataException("Image exceeds 20 MB");
                using (var reader = new BinaryReader(stream))
                {
                    var bytes = reader.ReadBytes((int)stream.Length); ValidateHeader(bytes);
                    var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    try
                    {
                        if (!ImageConversion.LoadImage(texture, bytes, false)) throw new InvalidDataException("Unable to decode image");
                        texture.filterMode = FilterMode.Point; return texture;
                    }
                    catch { UnityEngine.Object.Destroy(texture); throw; }
                }
            }
        }
    }
}
