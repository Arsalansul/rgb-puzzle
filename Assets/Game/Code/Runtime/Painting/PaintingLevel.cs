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
        public GameProgress CreateNew() => new GameProgress(PuzzleDefinition.FromColors(width, height,
            CanvasTextureView.ReadReference(reference, referenceUv, width, height)));
    }

    public static class GameLaunch
    {
        private static GameProgress pending;
        private static bool openGallery;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { pending = null; openGallery = false; }
        public static void RequestGallery() => openGallery = true;
        public static bool ConsumeGalleryRequest()
        {
            bool result = openGallery;
            openGallery = false;
            return result;
        }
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
