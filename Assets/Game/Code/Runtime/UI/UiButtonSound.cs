using RGBPixelCanvas.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace RGBPixelCanvas.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class UiButtonSound : MonoBehaviour
    {
        private Button button;
        private void Awake() => button = GetComponent<Button>();
        private void OnEnable() => button.onClick.AddListener(Play);
        private void OnDisable() => button.onClick.RemoveListener(Play);
        private void Play() { if (GameAudio.Instance) GameAudio.Instance.PlayUiClick(); }
    }
}
