using TMPro;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace RGBPixelCanvas.UI
{
    public sealed class PixelHoverView : MonoBehaviour
    {
        [SerializeField] private CanvasNavigationController navigation;
        [SerializeField] private CanvasTextureView textureView;
        [SerializeField] private RectTransform highlight, tooltip;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image currentSwatch, targetSwatch;
        private int lastX = -1, lastY = -1;
        private Color32 lastCurrent, lastTarget;
        private RectTransform[] edges;

        private void Awake() => edges = highlight.GetComponentsInChildren<RectTransform>(true);

        private void LateUpdate()
        {
            if (!textureView.IsReady || !navigation.Input.HasPointer || navigation.IsPanning ||
                !navigation.TryLocalPoint(navigation.Input.Position, out var point) ||
                !navigation.State.TryGetPixel(point.x, point.y, textureView.Width, textureView.Height, out int x, out int y))
            { Hide(); return; }
            highlight.gameObject.SetActive(true); tooltip.gameObject.SetActive(true);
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
            var parent = (RectTransform)tooltip.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, navigation.Input.Position, null, out var position);
            position += new Vector2(22, -22);
            position.x = Mathf.Clamp(position.x, parent.rect.xMin, parent.rect.xMax - tooltip.rect.width);
            position.y = Mathf.Clamp(position.y, parent.rect.yMin + tooltip.rect.height, parent.rect.yMax);
            tooltip.anchoredPosition = position;
            Color32 current = textureView.GetDisplayedColor(x, y), target = textureView.GetTargetColor(x, y);
            if (x != lastX || y != lastY || !current.Equals(lastCurrent) || !target.Equals(lastTarget))
            {
                label.text = $"PIXEL {x}, {y}\nNOW  {FormatRgb(current)}\nGOAL {FormatRgb(target)}";
                currentSwatch.color = current; targetSwatch.color = target;
                lastX = x; lastY = y; lastCurrent = current; lastTarget = target;
            }
        }

        private static string FormatRgb(Color32 color)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:0.##},{1:0.##},{2:0.##}",
                color.r / 255f, color.g / 255f, color.b / 255f);
        }

        private void Hide()
        {
            if (highlight) highlight.gameObject.SetActive(false);
            if (tooltip) tooltip.gameObject.SetActive(false);
        }
        private void OnDisable() => Hide();
    }
}
