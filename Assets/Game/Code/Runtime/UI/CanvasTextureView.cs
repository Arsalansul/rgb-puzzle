using RGBPixelCanvas.Canvas;
using RGBPixelCanvas.Painting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace RGBPixelCanvas.UI
{
    [RequireComponent(typeof(RawImage))]
    public sealed class CanvasTextureView : MonoBehaviour
    {
        private const int TileSize = 64;
        [SerializeField, Range(0, 1)] private float referenceGuideOpacity = .12f;
        private RawImage image;
        private Texture source;
        private Rect sourceUv;
        private Texture2D texture, tile;
        private Texture2D referenceTexture;
        public Texture2D ReferenceTexture => referenceTexture;
        public bool IsShowingReference { get; private set; }
        public void ShowReference(bool show)
        {
            if (!IsReady) return;
            IsShowingReference = show;
            image.texture = show ? referenceTexture : texture;
        }
        private Color[] reference;
        private RgbCanvasModel model;
        private IPaintCommandProcessor processor;
        private PixelRegion dirty;
        private bool partialUpload;
        public bool IsReady => model != null;
        public int Width => model?.Width ?? 0;
        public int Height => model?.Height ?? 0;

        public Color GetTargetColor(int x, int y)
        {
            model.ValidatePoint(x, y);
            return reference[y * model.Width + x];
        }
        public Color GetDisplayedColor(int x, int y)
        {
            model.ValidatePoint(x, y);
            // Tooltip reports paint data, never the faint reference guide.
            return PaintColor(y * model.Width + x);
        }

        public void Initialize(RgbCanvasModel canvas, IPaintCommandProcessor commands, Color[] target = null)
        {
            image = GetComponent<RawImage>();
            source = image.texture; sourceUv = image.uvRect;
            model = canvas; processor = commands;
            reference = target != null ? (Color[])target.Clone() : PuzzleDefinition.FromColors(model.Width, model.Height,
                ReadReference(source, sourceUv, model.Width, model.Height)).DisplayColors();
            referenceTexture = new Texture2D(model.Width, model.Height, TextureFormat.RGBA32, false)
                { name = "Target reference", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            referenceTexture.SetPixels(reference);
            referenceTexture.Apply(false, true);
            texture = new Texture2D(model.Width, model.Height, TextureFormat.RGBA32, false)
                { name = "Restoration Canvas", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            partialUpload = (SystemInfo.copyTextureSupport & CopyTextureSupport.Basic) != 0;
            if (partialUpload)
            {
                texture.Apply(false, true);
                tile = new Texture2D(TileSize, TileSize, TextureFormat.RGBA32, false);
            }
            image.texture = texture;
            image.uvRect = new Rect(0, 0, 1, 1);
            processor.Changed += MarkDirty;
            dirty = new PixelRegion(0, 0, model.Width, model.Height);
            Flush();
        }

        private void MarkDirty(PixelRegion region) => dirty = dirty.Union(region);
        private void LateUpdate() => Flush();

        public void Flush()
        {
            if (model == null || dirty.IsEmpty) return;
            if (partialUpload)
            {
                for (int y = dirty.Y; y < dirty.Y + dirty.Height; y += TileSize)
                for (int x = dirty.X; x < dirty.X + dirty.Width; x += TileSize)
                {
                    int width = Mathf.Min(TileSize, dirty.X + dirty.Width - x);
                    int height = Mathf.Min(TileSize, dirty.Y + dirty.Height - y);
                    var pixels = tile.GetPixelData<Color32>(0);
                    for (int row = 0; row < height; row++)
                    for (int col = 0; col < width; col++)
                        pixels[row * TileSize + col] = RenderPixel((y + row) * model.Width + x + col);
                    tile.Apply(false, false);
                    Graphics.CopyTexture(tile, 0, 0, 0, 0, width, height, texture, 0, 0, x, y);
                }
            }
            else
            {
                // Older GPUs cannot copy texture regions: retain a correct full-upload fallback.
                var pixels = texture.GetPixelData<Color32>(0);
                for (int y = dirty.Y; y < dirty.Y + dirty.Height; y++)
                for (int x = dirty.X; x < dirty.X + dirty.Width; x++)
                    pixels[y * model.Width + x] = RenderPixel(y * model.Width + x);
                texture.Apply(false, false);
            }
            dirty = default;
        }

        private Color RenderPixel(int index)
            => ComposeWithGuide(PaintColor(index), reference[index], referenceGuideOpacity);

        // Black is the unpainted/erased canvas. Non-black paint is opaque over the guide.
        public static Color ComposeWithGuide(Color paint, Color target, float opacity)
        {
            if (paint.r != 0 || paint.g != 0 || paint.b != 0) return paint;
            float strength = Mathf.Clamp01(opacity);
            return new Color(target.r * strength, target.g * strength, target.b * strength, 1);
        }

        private Color PaintColor(int index)
        {
            var channels = model.Channels;
            float r = channels[index * 3] / (float)model.Maximum;
            float g = channels[index * 3 + 1] / (float)model.Maximum;
            float b = channels[index * 3 + 2] / (float)model.Maximum;
            return new Color(r, g, b, 1);
        }

        public static Color32[] ReadReference(Texture source, Rect uv, int width, int height)
        {
            var previous = RenderTexture.active;
            var temporary = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            Texture2D copy = null;
            try
            {
                Graphics.Blit(source, temporary, uv.size, uv.position);
                RenderTexture.active = temporary;
                copy = new Texture2D(width, height, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                return copy.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(temporary);
                if (copy != null) Destroy(copy);
            }
        }

        public void Release()
        {
            if (processor != null) processor.Changed -= MarkDirty;
            if (image != null && (image.texture == texture || image.texture == referenceTexture))
            { image.texture = source; image.uvRect = sourceUv; }
            if (texture != null) Destroy(texture);
            if (tile != null) Destroy(tile);
            if (referenceTexture != null) Destroy(referenceTexture);
            referenceTexture = null; IsShowingReference = false;
            texture = null; tile = null; reference = null; model = null; processor = null;
        }
        private void OnDestroy() => Release();
    }
}
