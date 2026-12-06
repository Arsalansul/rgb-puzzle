using System;
using RGBPixelCanvas.Canvas;
using UnityEngine;
using UnityEngine.UI;

namespace RGBPixelCanvas.UI
{
    public sealed class BrushPaletteView : MonoBehaviour
    {
        [SerializeField] private Button redButton, greenButton, blueButton, sizeButton, undoButton;
        public event Action<PaintChannel> ChannelRequested;
        public event Action SizeRequested;
        public event Action UndoRequested;
        public bool IsConfigured => redButton && greenButton && blueButton && sizeButton && undoButton;
        private void OnEnable()
        {
            if (!IsConfigured) return;
            redButton.onClick.AddListener(SelectRed);
            greenButton.onClick.AddListener(SelectGreen);
            blueButton.onClick.AddListener(SelectBlue);
            sizeButton.onClick.AddListener(ChangeSize);
            undoButton.onClick.AddListener(Undo);
        }
        private void OnDisable()
        {
            if (!IsConfigured) return;
            redButton.onClick.RemoveListener(SelectRed);
            greenButton.onClick.RemoveListener(SelectGreen);
            blueButton.onClick.RemoveListener(SelectBlue);
            sizeButton.onClick.RemoveListener(ChangeSize);
            undoButton.onClick.RemoveListener(Undo);
        }
        private void SelectRed() => ChannelRequested?.Invoke(PaintChannel.Red);
        private void SelectGreen() => ChannelRequested?.Invoke(PaintChannel.Green);
        private void SelectBlue() => ChannelRequested?.Invoke(PaintChannel.Blue);
        private void ChangeSize() => SizeRequested?.Invoke();
        private void Undo() => UndoRequested?.Invoke();
        public void Show(PaintChannel selected, bool canUndo, int sizeIndex)
        {
            SetSelected(redButton, selected == PaintChannel.Red);
            SetSelected(greenButton, selected == PaintChannel.Green);
            SetSelected(blueButton, selected == PaintChannel.Blue);
            undoButton.interactable = canUndo;
            var colors = sizeButton.colors;
            colors.normalColor = Color.Lerp(Color.gray, Color.white, sizeIndex / 2f);
            sizeButton.colors = colors;
        }
        private static void SetSelected(Button button, bool selected)
        {
            var colors = button.colors;
            colors.normalColor = selected ? Color.white : new Color(.45f, .45f, .45f, 1);
            button.colors = colors;
        }
    }
}
