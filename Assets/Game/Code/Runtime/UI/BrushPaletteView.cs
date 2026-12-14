using System;
using RGBPixelCanvas.Canvas;
using UnityEngine;
using UnityEngine.UI;

namespace RGBPixelCanvas.UI
{
    public sealed class BrushPaletteView : MonoBehaviour
    {
        [SerializeField] private Button redButton, greenButton, blueButton;
        [SerializeField] private Graphic redSelection, greenSelection, blueSelection;
        [SerializeField] private RGBPixelCanvas.Input.CanvasNavigationInput keyboardInput;
        public event Action<PaintChannel> ChannelRequested;
        public event Action<PaintChannel> ChannelChanged;
        private PaintChannel shownChannel;
        public Color ChannelColor => shownChannel == PaintChannel.Red ? Color.red :
            shownChannel == PaintChannel.Green ? Color.green : Color.blue;
        private bool hasShownChannel;
        public bool IsConfigured => redButton && greenButton && blueButton;
        private void OnEnable()
        {
            if (!IsConfigured) return;
            redButton.onClick.AddListener(SelectRed);
            greenButton.onClick.AddListener(SelectGreen);
            blueButton.onClick.AddListener(SelectBlue);
            if (keyboardInput) keyboardInput.ChannelRequested += RequestChannel;
        }
        private void OnDisable()
        {
            if (!IsConfigured) return;
            redButton.onClick.RemoveListener(SelectRed);
            greenButton.onClick.RemoveListener(SelectGreen);
            blueButton.onClick.RemoveListener(SelectBlue);
            if (keyboardInput) keyboardInput.ChannelRequested -= RequestChannel;
        }
        private void RequestChannel(PaintChannel channel) => ChannelRequested?.Invoke(channel);
        private void SelectRed() => ChannelRequested?.Invoke(PaintChannel.Red);
        private void SelectGreen() => ChannelRequested?.Invoke(PaintChannel.Green);
        private void SelectBlue() => ChannelRequested?.Invoke(PaintChannel.Blue);
        public void Show(PaintChannel selected, bool channelMode = true)
        {
            bool changed = hasShownChannel && shownChannel != selected;
            shownChannel = selected;
            hasShownChannel = true;
            SetSelected(redButton, channelMode && selected == PaintChannel.Red);
            SetSelected(greenButton, channelMode && selected == PaintChannel.Green);
            SetSelected(blueButton, channelMode && selected == PaintChannel.Blue);
            if (redSelection) redSelection.enabled = channelMode && selected == PaintChannel.Red;
            if (greenSelection) greenSelection.enabled = channelMode && selected == PaintChannel.Green;
            if (blueSelection) blueSelection.enabled = channelMode && selected == PaintChannel.Blue;
            if (changed) ChannelChanged?.Invoke(selected);
        }
        private static void SetSelected(Button button, bool selected)
        {
            var colors = button.colors;
            colors.normalColor = selected ? Color.white : new Color(.45f, .45f, .45f, 1);
            button.colors = colors;
        }
    }
}
