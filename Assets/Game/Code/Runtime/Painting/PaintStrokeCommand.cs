using RGBPixelCanvas.Canvas;
using UnityEngine;

namespace RGBPixelCanvas.Painting
{
    public readonly struct PaintStrokeCommand
    {
        public readonly Vector2Int From;
        public readonly Vector2Int To;
        public readonly int Radius;
        public readonly PaintChannel Channel;
        public readonly byte Amount;

        public PaintStrokeCommand(Vector2Int from, Vector2Int to, int radius, PaintChannel channel, byte amount)
        { From = from; To = to; Radius = radius; Channel = channel; Amount = amount; }

        public void Execute(RgbCanvasModel model)
        {
            var distance = Vector2Int.Distance(From, To);
            var steps = Mathf.Max(1, Mathf.CeilToInt(distance / Mathf.Max(1f, Radius * 0.35f)));
            for (var i = 0; i <= steps; i++)
            {
                var point = Vector2.Lerp(From, To, i / (float)steps);
                model.AddCircle(Mathf.RoundToInt(point.x), Mathf.RoundToInt(point.y), Radius, Channel, Amount);
            }
        }
    }
}
