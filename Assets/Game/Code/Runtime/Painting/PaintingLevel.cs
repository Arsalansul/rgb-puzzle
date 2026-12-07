using UnityEngine;
using RGBPixelCanvas.UI;

namespace RGBPixelCanvas.Painting
{
    [CreateAssetMenu(menuName = "RGB Pixel Canvas/Painting Level")]
    public sealed class PaintingLevel : ScriptableObject
    {
        [SerializeField] private Texture reference;
        [SerializeField] private Rect referenceUv = new Rect(0, 0, 1, 1);
        [SerializeField, Range(1, 2048)] private int width = 10, height = 10;
        public GameProgress CreateNew() => new GameProgress
        {
            width = width, height = height,
            reference = CanvasTextureView.ReadReference(reference, referenceUv, width, height),
            channels = new int[width * height * 3]
        };
    }

    public static class GameLaunch
    {
        private static GameProgress pending;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => pending = null;
        public static void Set(GameProgress parameters)
        {
            if (parameters == null || !parameters.IsValid()) throw new System.ArgumentException("Invalid launch parameters");
            pending = parameters;
        }
        public static GameProgress Consume(PaintingLevel fallback)
        {
            var result = pending ?? fallback.CreateNew();
            pending = null;
            return result;
        }
    }
}
