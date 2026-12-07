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

        private void Update()
        {
            if (!canvasView.IsReady) return;
            referenceImage.texture = canvasView.ReferenceTexture;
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
