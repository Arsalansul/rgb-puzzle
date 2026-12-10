using System.Globalization;
using RGBPixelCanvas.Canvas;
using RGBPixelCanvas.Input;
using RGBPixelCanvas.Painting;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;

namespace RGBPixelCanvas.UI
{
    public sealed class PixelHintView : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Button button;
        [SerializeField] private TMP_Text counter, status;
        [SerializeField] private GameObject statusBackground;
        private bool hintSpentThisSession;
        [SerializeField] private CanvasNavigationController navigation;
        [SerializeField] private CanvasNavigationInput input;
        [SerializeField] private CanvasPointerInput surface;
        [SerializeField] private CanvasTextureView textureView;
        [SerializeField] private RectTransform marker;
        [SerializeField] private RectTransform[] strokes;
        private PixelHints hints;
        private RgbCanvasModel model;
        private PuzzleDefinition puzzle;
        private readonly LocalizedString title = new LocalizedString("UI", "hint.button");
        private readonly LocalizedString message = new LocalizedString("UI", "hint.ready");
        private string titleTemplate;
        private UnityEngine.UI.Outline[] outlines;
        public PixelHints State => hints;

        private void Awake()
        {
            outlines = new UnityEngine.UI.Outline[strokes.Length];
            for (int i = 0; i < strokes.Length; i++) outlines[i] = strokes[i].GetComponent<UnityEngine.UI.Outline>();
        }

        public void Initialize(PixelHints state, RgbCanvasModel canvas, PuzzleDefinition target)
        {
            if (hints != null) hints.Changed -= Refresh;
            hints = state; model = canvas; puzzle = target;
            hints.Changed += Refresh;
            Refresh();
        }
        private void OnEnable()
        {
            button.onClick.AddListener(RequestHint);
            title.StringChanged += TitleChanged;
            message.StringChanged += MessageChanged;
        }
        private void TitleChanged(string value) { titleTemplate = value; Refresh(); }
        private void MessageChanged(string value) => status.text = value;
        private void Refresh()
        {
            if (hints == null) return;
            counter.text = string.IsNullOrEmpty(titleTemplate) ? string.Empty :
                string.Format(CultureInfo.InvariantCulture, titleTemplate, hints.Remaining, PixelHints.InitialCount);
            SetMessage(hints.ActivePixel >= 0 ? "hint.found" : hints.Remaining == 0 ? "hint.empty" : "hint.ready");
            if (hints.ActivePixel < 0) hintSpentThisSession = false;
            ShowStatus(hintSpentThisSession && hints.ActivePixel >= 0);
        }
        private void ShowStatus(bool show)
        {
            if (status) status.gameObject.SetActive(show);
            if (statusBackground) statusBackground.SetActive(show);
        }
        private void SetMessage(string key)
        {
            if (message.TableEntryReference.Key != key) message.TableEntryReference = key;
        }
        public void RequestHint()
        {
            if (hints == null || !isActiveAndEnabled || surface.IsBlocked || input.IsSuspended || textureView.IsShowingReference) return;
            surface.CancelStroke();
            var result = hints.Request(model, puzzle);
            if (result == PixelHintResult.Found) hintSpentThisSession = true;
            if (result == PixelHintResult.Found || result == PixelHintResult.Repeated)
            {
                navigation.FocusPixel(hints.ActivePixel % model.Width, hints.ActivePixel / model.Width, model.Width, model.Height);
                SetMessage("hint.found");
            }
            else SetMessage(result == PixelHintResult.NoErrors ? "hint.none" : "hint.empty");
            ShowStatus(hintSpentThisSession && hints.ActivePixel >= 0);
        }
        private void LateUpdate()
        {
            bool blocked = surface.IsBlocked || input.IsSuspended || textureView.IsShowingReference;
            ShowStatus(hintSpentThisSession && hints != null && hints.ActivePixel >= 0 && !blocked);
            button.interactable = hints != null && !blocked;
            bool visible = hints != null && hints.ActivePixel >= 0 && !blocked;
            marker.gameObject.SetActive(visible);
            if (!visible) return;
            var size = navigation.Content.rect.size;
            int x = hints.ActivePixel % model.Width, y = hints.ActivePixel / model.Width;
            marker.sizeDelta = new Vector2(size.x / model.Width, size.y / model.Height);
            marker.anchoredPosition = new Vector2(((x + .5f) / model.Width - .5f) * size.x, ((y + .5f) / model.Height - .5f) * size.y);
            float thickness = Mathf.Min(Mathf.Min(marker.sizeDelta.x, marker.sizeDelta.y) * .12f, 2f / (float)navigation.State.Zoom);
            for (int i = 0; i < strokes.Length; i++)
            {
                strokes[i].sizeDelta = i % 2 == 0 ? new Vector2(marker.sizeDelta.x * .3f, thickness) : new Vector2(thickness, marker.sizeDelta.y * .3f);
                outlines[i].effectDistance = new Vector2(thickness * .5f, -thickness * .5f);
            }
        }
        private void OnDisable()
        {
            if (button) button.onClick.RemoveListener(RequestHint);
            title.StringChanged -= TitleChanged;
            message.StringChanged -= MessageChanged;
            if (marker) marker.gameObject.SetActive(false);
            hintSpentThisSession = false;
            ShowStatus(false);
        }
        private void OnDestroy() { if (hints != null) hints.Changed -= Refresh; }
    }
}
