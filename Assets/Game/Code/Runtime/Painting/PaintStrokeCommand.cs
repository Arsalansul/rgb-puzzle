using System;
using RGBPixelCanvas.Canvas;

namespace RGBPixelCanvas.Painting
{
    public readonly struct PaintStrokeCommand
    {
        public readonly int FromX, FromY, ToX, ToY, Size, Amount;
        public readonly PaintChannel Channel;
        public readonly bool ReplaceColor;
        public readonly MixedColor Color;
        public PaintStrokeCommand(int fromX, int fromY, int toX, int toY, MixedColor color)
        {
            FromX = fromX; FromY = fromY; ToX = toX; ToY = toY;
            Size = 1; Channel = PaintChannel.Red; Amount = 0;
            ReplaceColor = true; Color = color;
        }
        public PaintStrokeCommand(int fromX, int fromY, int toX, int toY,
            int size, PaintChannel channel, int amount)
        {
            if (size < 1 || amount == 0) throw new ArgumentOutOfRangeException(nameof(size));
            RgbCanvasModel.ValidateChannel(channel);
            FromX = fromX; FromY = fromY; ToX = toX; ToY = toY;
            Size = size; Channel = channel; Amount = amount;
            ReplaceColor = false; Color = default;
        }
    }
}
