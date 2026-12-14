using TMPro;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization;

namespace RGBPixelCanvas.UI
{
    public sealed class PixelHoverView : MonoBehaviour
    {
        [SerializeField] private CanvasNavigationController navigation;
        [SerializeField] private CanvasTextureView textureView;
        [SerializeField] private RectTransform highlight, tooltip;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image currentSwatch, targetSwatch;
        internal const string RatiosKey = "settings.showColorRatios";
        private static bool? showRatios;
        internal static bool ShowRatios
        {
            get => showRatios ??= PlayerPrefs.GetInt(RatiosKey, 1) != 0;
            set
            {
                showRatios = value;
                PlayerPrefs.SetInt(RatiosKey, value ? 1 : 0);
            }
        }
        private int lastX = -1, lastY = -1;
        private Color lastCurrent, lastTarget;
        private RectTransform[] edges;
        private readonly LocalizedString tooltipText = new LocalizedString("UI", "pixel.tooltip");
        private string template;
        private void OnEnable() => tooltipText.StringChanged += OnTemplateChanged;
        private void OnTemplateChanged(string value) { template = value; lastX = -1; }

        private void Awake() => edges = highlight.GetComponentsInChildren<RectTransform>(true);

        private void LateUpdate()
        {
            if (!textureView.IsReady || !navigation.Input.HasPointer || navigation.IsPanning ||
                !navigation.TryLocalPoint(navigation.Input.Position, out var point) ||
                !navigation.State.TryGetPixel(point.x, point.y, textureView.Width, textureView.Height, out int x, out int y))
            { Hide(); return; }
            highlight.gameObject.SetActive(true);
            var size = navigation.Content.rect.size;
            highlight.sizeDelta = new Vector2(size.x / textureView.Width, size.y / textureView.Height);
            highlight.anchoredPosition = new Vector2((x + .5f) / textureView.Width * size.x - size.x * .5f,
                (y + .5f) / textureView.Height * size.y - size.y * .5f);
            float thickness = Mathf.Min(Mathf.Min(highlight.sizeDelta.x, highlight.sizeDelta.y) * .25f,
                1.5f / (float)navigation.State.Zoom);
            foreach (var edge in edges)
            {
                if (edge == highlight) continue;
                edge.sizeDelta = edge.anchorMin.x != edge.anchorMax.x
                    ? new Vector2(0, thickness) : new Vector2(thickness, 0);
            }
            tooltip.gameObject.SetActive(ShowRatios);
            if (!ShowRatios) return;
            var parent = (RectTransform)tooltip.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, navigation.Input.Position, null, out var position);
            position += new Vector2(22, -22);
            position.x = Mathf.Clamp(position.x, parent.rect.xMin, parent.rect.xMax - tooltip.rect.width);
            position.y = Mathf.Clamp(position.y, parent.rect.yMin + tooltip.rect.height, parent.rect.yMax);
            tooltip.anchoredPosition = position;
            Color current = textureView.GetDisplayedColor(x, y), target = textureView.GetTargetColor(x, y);
            if (x != lastX || y != lastY || !current.Equals(lastCurrent) || !target.Equals(lastTarget))
            {
                label.text = string.IsNullOrEmpty(template) ? string.Empty :
                    string.Format(CultureInfo.InvariantCulture, template, x, y, FormatRgb(current), FormatRgb(target));
                currentSwatch.color = current; targetSwatch.color = target;
                lastX = x; lastY = y; lastCurrent = current; lastTarget = target;
            }
        }

        private static string FormatRgb(Color color)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:0.00},{1:0.00},{2:0.00}",
                color.r, color.g, color.b);
        }

        private void Hide()
        {
            if (highlight) highlight.gameObject.SetActive(false);
            if (tooltip) tooltip.gameObject.SetActive(false);
        }
        private void OnDisable() { tooltipText.StringChanged -= OnTemplateChanged; Hide(); }
    }
}
