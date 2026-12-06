using UnityEngine;
namespace RGBPixelCanvas.Painting
{
    [CreateAssetMenu(menuName = "RGB Pixel Canvas/Brush Settings")]
    public sealed class BrushSettings : ScriptableObject
    {
        [SerializeField, Range(64, 2048)] private int canvasSize = 1000;
        [SerializeField, Range(1, 128)] private int pixelSize = 1;
        [SerializeField, Range(1, 65535)] private int amount = 2400;
        [SerializeField, Range(1, 60)] private int impactsPerSecond = 20;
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
