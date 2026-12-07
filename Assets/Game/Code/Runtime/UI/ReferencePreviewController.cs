using RGBPixelCanvas.Input;
using UnityEngine;
using UnityEngine.UI;

namespace RGBPixelCanvas.UI
{
    [DefaultExecutionOrder(-50)]
    public sealed class ReferencePreviewController : MonoBehaviour
    {
        [SerializeField] private CanvasNavigationInput input;
        [SerializeField] private CanvasPointerInput paintInput;
        [SerializeField] private CanvasTextureView canvasView;
        [SerializeField] private RawImage referenceImage;
        private Vector2 previewBounds;
        private void Awake() => previewBounds = referenceImage.rectTransform.sizeDelta;

        private void Update()
        {
            if (!canvasView.IsReady) return;
            if (referenceImage.texture != canvasView.ReferenceTexture)
            {
                referenceImage.texture = canvasView.ReferenceTexture;
                float scale = Mathf.Min(previewBounds.x / canvasView.Width, previewBounds.y / canvasView.Height);
                referenceImage.rectTransform.sizeDelta = new Vector2(canvasView.Width * scale, canvasView.Height * scale);
            }
            SetPreview(input.PreviewHeld);
        }

        public void SetPreview(bool visible)
        {
            paintInput.SetPreviewBlocked(visible);
            canvasView.ShowReference(visible);
        }

        private void OnDisable() => SetPreview(false);
        private void OnApplicationFocus(bool focused) { if (!focused) SetPreview(false); }
    }
}
