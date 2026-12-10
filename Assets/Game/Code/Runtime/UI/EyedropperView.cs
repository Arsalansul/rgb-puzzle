using RGBPixelCanvas.Input;
using RGBPixelCanvas.Painting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RGBPixelCanvas.UI
{
    public sealed class EyedropperView : MonoBehaviour
    {
        [SerializeField] private Button sampleButton, colorButton;
        [SerializeField] private Image swatch;
        [SerializeField] private TMP_Text colorLabel;
        [SerializeField] private Outline colorOutline, sampleOutline;
        [SerializeField] private CanvasNavigationInput input;
        private MixedPalette colors;
        private EyedropperTool tool;
        public void Initialize(MixedPalette state, EyedropperTool picker)
        {
            Unbind(); colors = state; tool = picker;
            if (isActiveAndEnabled) Bind();
            Refresh();
        }
        private void OnEnable() { if (tool != null) Bind(); }
        private void Bind()
        {
            Unbind();
            colors.Changed += Refresh; tool.Changed += Refresh;
            sampleButton.onClick.AddListener(Sample); colorButton.onClick.AddListener(Select);
            input.EyedropperRequested += Sample; input.SavedColorRequested += Select; input.CancelRequested += Cancel;
        }
        private void Unbind()
        {
            if (colors != null) colors.Changed -= Refresh;
            if (tool != null) tool.Changed -= Refresh;
            if (sampleButton) sampleButton.onClick.RemoveListener(Sample);
            if (colorButton) colorButton.onClick.RemoveListener(Select);
            if (input) { input.EyedropperRequested -= Sample; input.SavedColorRequested -= Select; input.CancelRequested -= Cancel; }
        }
        private void Sample() { if (!input.IsSuspended && !input.PreviewHeld) tool.Toggle(); }
        private void Select() { if (!input.IsSuspended && !input.PreviewHeld) tool.SelectColor(); }
        private void Cancel() => tool.Cancel();
        private void Refresh()
        {
            if (colors == null) return;
            var c = colors.Active;
            swatch.color = new Color(c.R / 100f, c.G / 100f, c.B / 100f);
            colorLabel.color = (c.R * .2126f + c.G * .7152f + c.B * .0722f) > 55 ? Color.black : Color.white;
            colorOutline.effectColor = colors.Enabled && !tool.IsPicking ? Color.white : new Color(.45f,.4f,.3f);
            sampleOutline.enabled = tool.IsPicking;
        }
        private void OnDisable() { Unbind(); tool?.Cancel(); }
    }
}
