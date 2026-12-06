using System;
using RGBPixelCanvas.Canvas;

namespace RGBPixelCanvas.Painting
{
    public readonly struct PaintStrokeCommand
    {
        public readonly int FromX, FromY, ToX, ToY, Radius, Amount;
        public readonly PaintChannel Channel;
        public PaintStrokeCommand(int fromX, int fromY, int toX, int toY,
            int radius, PaintChannel channel, int amount)
        {
            if (radius < 1 || amount < 1) throw new ArgumentOutOfRangeException(nameof(radius));
            RgbCanvasModel.ValidateChannel(channel);
            FromX = fromX; FromY = fromY; ToX = toX; ToY = toY;
            Radius = radius; Channel = channel; Amount = amount;
        }
    }
}
