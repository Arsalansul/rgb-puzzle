using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RGBPixelCanvas.UI
{
    public sealed class GalleryCardView : MonoBehaviour
    {
        [SerializeField] private RawImage preview;
        [SerializeField] private TMP_Text title, details, progress, actionLabel;
        [SerializeField] private Button action;
        private Action selected;
        private void OnEnable() => action.onClick.AddListener(Select);
        private void OnDisable() => action.onClick.RemoveListener(Select);
        private void Select() => selected?.Invoke();
        public void Clear() { selected = null; preview.texture = null; }
        public void Bind(Texture image, string name, string size, string state, string button, Action onSelect)
        {
            preview.texture = image;
            float ratio = (float)image.width / image.height;
            preview.rectTransform.sizeDelta = ratio >= 1 ? new Vector2(260, 260 / ratio) : new Vector2(260 * ratio, 260);
            title.text = name; details.text = size; progress.text = state; actionLabel.text = button;
            selected = onSelect;
        }
    }
}
