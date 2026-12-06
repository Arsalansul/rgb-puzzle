using System;
using System.Collections.Generic;
using RGBPixelCanvas.Canvas;

namespace RGBPixelCanvas.Painting
{
    public sealed class LocalPaintProcessor : IPaintCommandProcessor
    {
        private readonly RgbCanvasModel model;
        private readonly int undoLimit;
        private readonly List<ushort[]> history = new List<ushort[]>();
        private ushort[] beforeStroke;
        private bool strokeChanged;
        public event Action<PixelRegion> Changed;
        public bool CanUndo => history.Count > 0;
        public LocalPaintProcessor(RgbCanvasModel model, int undoLimit)
        {
            this.model = model ?? throw new ArgumentNullException(nameof(model));
            this.undoLimit = Math.Max(0, undoLimit);
        }
        public void BeginStroke()
        {
            EndStroke();
            beforeStroke = undoLimit > 0 ? model.Capture() : null;
            strokeChanged = false;
        }
        public void EndStroke()
        {
            if (strokeChanged && beforeStroke != null)
            {
                if (history.Count == undoLimit) history.RemoveAt(0);
                history.Add(beforeStroke);
            }
            beforeStroke = null;
            strokeChanged = false;
        }
        public void Execute(in PaintStrokeCommand command)
        {
            model.ValidatePoint(command.FromX, command.FromY);
            model.ValidatePoint(command.ToX, command.ToY);
            RgbCanvasModel.ValidateChannel(command.Channel);
            if (command.Radius < 1 || command.Amount < 1 || command.Radius > Math.Max(model.Width, model.Height))
                throw new ArgumentOutOfRangeException(nameof(command));
            int minX = Math.Max(0, Math.Min(command.FromX, command.ToX) - command.Radius);
            int minY = Math.Max(0, Math.Min(command.FromY, command.ToY) - command.Radius);
            int maxX = Math.Min(model.Width - 1, Math.Max(command.FromX, command.ToX) + command.Radius);
            int maxY = Math.Min(model.Height - 1, Math.Max(command.FromY, command.ToY) + command.Radius);
            double dx = command.ToX - command.FromX, dy = command.ToY - command.FromY;
            double lengthSquared = dx * dx + dy * dy;
            double radiusSquared = (double)command.Radius * command.Radius;
            bool changed = false;
            // A swept disk paints each pixel once, including a stationary click.
            for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                double t = lengthSquared == 0 ? 0 : Math.Max(0, Math.Min(1,
                    ((x - command.FromX) * dx + (y - command.FromY) * dy) / lengthSquared));
                double px = x - command.FromX - t * dx, py = y - command.FromY - t * dy;
                if (px * px + py * py <= radiusSquared)
                    changed |= model.Add(x, y, command.Channel, command.Amount);
            }
            if (!changed) return;
            strokeChanged = true;
            Changed?.Invoke(new PixelRegion(minX, minY, maxX - minX + 1, maxY - minY + 1));
        }
        public bool Undo()
        {
            EndStroke();
            if (!CanUndo) return false;
            int index = history.Count - 1;
            model.Restore(history[index]); history.RemoveAt(index);
            Changed?.Invoke(new PixelRegion(0, 0, model.Width, model.Height));
            return true;
        }
    }
}
