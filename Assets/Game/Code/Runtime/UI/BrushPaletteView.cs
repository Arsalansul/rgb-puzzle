using System;
using RGBPixelCanvas.Canvas;
using UnityEngine;
using UnityEngine.UI;

namespace RGBPixelCanvas.UI
{
    public sealed class BrushPaletteView : MonoBehaviour
    {
        [SerializeField] private Button redButton, greenButton, blueButton, undoButton;
        public event Action<PaintChannel> ChannelRequested;
        public event Action UndoRequested;
        public bool IsConfigured => redButton && greenButton && blueButton && undoButton;
        private void OnEnable()
        {
            if (!IsConfigured) return;
            redButton.onClick.AddListener(SelectRed);
            greenButton.onClick.AddListener(SelectGreen);
            blueButton.onClick.AddListener(SelectBlue);
            undoButton.onClick.AddListener(Undo);
        }
        private void OnDisable()
        {
            if (!IsConfigured) return;
            redButton.onClick.RemoveListener(SelectRed);
            greenButton.onClick.RemoveListener(SelectGreen);
            blueButton.onClick.RemoveListener(SelectBlue);
            undoButton.onClick.RemoveListener(Undo);
        }
        private void SelectRed() => ChannelRequested?.Invoke(PaintChannel.Red);
        private void SelectGreen() => ChannelRequested?.Invoke(PaintChannel.Green);
        private void SelectBlue() => ChannelRequested?.Invoke(PaintChannel.Blue);
        private void Undo() => UndoRequested?.Invoke();
        public void Show(PaintChannel selected, bool canUndo)
        {
            SetSelected(redButton, selected == PaintChannel.Red);
            SetSelected(greenButton, selected == PaintChannel.Green);
            SetSelected(blueButton, selected == PaintChannel.Blue);
            undoButton.interactable = canUndo;
        }
        private static void SetSelected(Button button, bool selected)
        {
            var colors = button.colors;
            colors.normalColor = selected ? Color.white : new Color(.45f, .45f, .45f, 1);
            button.colors = colors;
        }
    }
}
