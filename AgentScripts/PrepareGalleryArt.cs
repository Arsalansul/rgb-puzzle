using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;

// Reproducible technical reduction of approved concepts, not runtime generation.
public static class PrepareGalleryArt
{
    public static string Build()
    {
        string folder = "Assets/Game/Art/Gallery";
        Directory.CreateDirectory(folder);
        Directory.CreateDirectory("Temp/GalleryArt");
        string[] names = { "heart", "penguin", "duck", "reindeer" };
        int[] sizes = { 20, 32, 40, 48 };
        string[] palettes = {
            "000000 292929 FF0019 BD0026 FFF4DA",
            "000000 282D3B 526D89 FFFFFF FF2635 B8001B FFAD00 E78400 53BB34 91D64E 086327",
            "000000 282D3B 526D89 7297B5 FFDF22 FFB900 FFF27C FF8500 C74400 FF2635 B8001B FFFFFF",
            "000000 293B45 53291D 84402A C66B30 EAA263 FFE0AF FF333D BA171D F67B70 FFF2D7"
        };
        var report = new System.Text.StringBuilder();
        for (int n = 0; n < names.Length; n++)
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            source.LoadImage(File.ReadAllBytes("Docs/Art/Gallery/" + names[n] + "-black-concept-v1.png"));
            var palette = palettes[n].Split(' ').Select(hex => { ColorUtility.TryParseHtmlString("#" + hex, out var c); return (Color32)c; }).ToArray();
            int size = sizes[n];
            var pixels = new Color32[size * size];
            // Sample cell centres: unlike bilinear resizing this does not introduce edge blends.
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                Color32 c = source.GetPixel(Mathf.Min(source.width - 1, (int)((x + .5f) * source.width / size)),
                    Mathf.Min(source.height - 1, (int)((y + .5f) * source.height / size)));
                int best = 0, distance = int.MaxValue;
                for (int p = 0; p < palette.Length; p++)
                {
                    int r = c.r - palette[p].r, g = c.g - palette[p].g, b = c.b - palette[p].b;
                    int d = r*r + g*g + b*b;
                    if (d < distance) { distance = d; best = p; }
                }
                pixels[y * size + x] = palette[best];
            }
            var target = new Texture2D(size, size, TextureFormat.RGBA32, false);
            target.SetPixels32(pixels); target.Apply();
            string path = folder + "/" + names[n] + ".png";
            File.WriteAllBytes(path, target.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None; importer.isReadable = true;
            importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport();
            var preview = new Texture2D(size * 10, size * 10, TextureFormat.RGBA32, false);
            var enlarged = new Color32[preview.width * preview.height];
            for (int y = 0; y < preview.height; y++) for (int x = 0; x < preview.width; x++) enlarged[y * preview.width + x] = pixels[y / 10 * size + x / 10];
            preview.SetPixels32(enlarged); preview.Apply();
            File.WriteAllBytes("Temp/GalleryArt/" + names[n] + ".png", preview.EncodeToPNG());
            report.AppendLine(names[n] + ": " + size + "x" + size + ", colors=" + pixels.Distinct().Count());
            UnityEngine.Object.DestroyImmediate(source); UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(preview);
        }
        AssetDatabase.Refresh();
        return report.ToString();
    }
}
