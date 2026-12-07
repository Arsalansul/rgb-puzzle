using RGBPixelCanvas.Audio;
using RGBPixelCanvas.Canvas;
using UnityEngine;

namespace RGBPixelCanvas.UI
{
    [RequireComponent(typeof(BrushPaletteView))]
    public sealed class PaletteAudioFeedback : MonoBehaviour
    {
        private BrushPaletteView palette;
        private void Awake() => palette = GetComponent<BrushPaletteView>();
        private void OnEnable() => palette.ChannelChanged += Play;
        private void OnDisable() => palette.ChannelChanged -= Play;
        private void Play(PaintChannel channel) { if (GameAudio.Instance) GameAudio.Instance.PlayColorSwitch(); }
    }
}
