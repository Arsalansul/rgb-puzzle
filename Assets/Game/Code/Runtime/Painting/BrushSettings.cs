using UnityEngine;
namespace RGBPixelCanvas.Painting
{
    [CreateAssetMenu(menuName = "RGB Pixel Canvas/Brush Settings")]
    public sealed class BrushSettings : ScriptableObject
    {
        [SerializeField, Range(1, 2048)] private int canvasSize = 10;
        [SerializeField, Range(1, 128)] private int pixelSize = 1;
        [SerializeField, Range(1, 100)] private int amount = 1;
        [SerializeField, Range(1, 60)] private int impactsPerSecond = 10;
        [SerializeField, Range(0, 8)] private int undoLimit = 4;
        [SerializeField, Range(0, 0.5f)] private float underpaintingBrightness = 0.22f;
        public int CanvasSize => canvasSize;
        public int PixelSize => Mathf.Clamp(pixelSize, 1, 128);
        public int Amount => amount;
        public int ImpactsPerSecond => impactsPerSecond;
        public int UndoLimit => undoLimit;
        public float UnderpaintingBrightness => underpaintingBrightness;
    }
}
