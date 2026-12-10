using System;
using RGBPixelCanvas.Canvas;

namespace RGBPixelCanvas.Painting
{
    public readonly struct MixedColor
    {
        public readonly byte R, G, B;
        public MixedColor(int r, int g, int b)
        {
            if (r < 0 || r > 100 || g < 0 || g > 100 || b < 0 || b > 100)
                throw new ArgumentOutOfRangeException(nameof(r));
            R = (byte)r; G = (byte)g; B = (byte)b;
        }
    }
    // Per-session personal tools, separate from the shared puzzle canvas.
    public sealed class MixedPalette
    {
        public const int SlotCount = 3;
        private readonly MixedColor?[] slots = new MixedColor?[SlotCount];
        public MixedColor Active { get; private set; }
        public bool Enabled { get; private set; }
        public event Action Changed;
        public MixedColor? GetSlot(int slot) { ValidateSlot(slot); return slots[slot]; }
        public void SetEnabled(bool value) { if (Enabled == value) return; Enabled = value; Changed?.Invoke(); }
        public void SetActive(MixedColor color)
        {
            if (Active.R == color.R && Active.G == color.G && Active.B == color.B) return;
            Active = color; Changed?.Invoke();
        }
        public void SetChannel(PaintChannel channel, int value)
        {
            RgbCanvasModel.ValidateChannel(channel);
            SetActive(new MixedColor(channel == PaintChannel.Red ? value : Active.R,
                channel == PaintChannel.Green ? value : Active.G, channel == PaintChannel.Blue ? value : Active.B));
        }
        public void SelectSlot(int slot)
        {
            ValidateSlot(slot);
            if (slots[slot].HasValue) SetActive(slots[slot].Value); else Store(slot);
        }
        public void Store(int slot) { ValidateSlot(slot); slots[slot] = Active; Changed?.Invoke(); }
        internal void RestoreSlot(int slot, MixedColor color) { ValidateSlot(slot); slots[slot] = color; }
        private static void ValidateSlot(int slot)
        { if (slot < 0 || slot >= SlotCount) throw new ArgumentOutOfRangeException(nameof(slot)); }
    }
}
