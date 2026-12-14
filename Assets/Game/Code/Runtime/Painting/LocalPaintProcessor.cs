using System;
using System.Collections.Generic;
using RGBPixelCanvas.Canvas;

namespace RGBPixelCanvas.Painting
{
    public sealed class LocalPaintProcessor : IPaintCommandProcessor
    {
        private readonly RgbCanvasModel model;
        private readonly int undoLimit;
        private const int SnapRadius = 3;
        private readonly PuzzleDefinition puzzle;
        private PaintStrokeCommand lastCommand;
        private bool hasEndpoint;
        private readonly List<ushort[]> history = new List<ushort[]>();
        private ushort[] beforeStroke;
        private bool strokeChanged;
        private readonly uint[] visited;
        private uint generation;
        public event Action<PixelRegion> Changed;
        public bool CanUndo => history.Count > 0;
        public LocalPaintProcessor(RgbCanvasModel model, int undoLimit, PuzzleDefinition puzzle = null)
        {
            this.model = model ?? throw new ArgumentNullException(nameof(model));
            if (puzzle != null && (puzzle.Width != model.Width || puzzle.Height != model.Height))
                throw new ArgumentException("Puzzle dimensions must match the canvas", nameof(puzzle));
            this.puzzle = puzzle;
            this.undoLimit = Math.Max(0, undoLimit);
            visited = new uint[model.Width * model.Height];
        }
        public void BeginStroke()
        {
            EndStroke();
            beforeStroke = undoLimit > 0 ? model.Capture() : null;
            strokeChanged = false;
        }
        public void EndStroke()
        {
            if (hasEndpoint)
            {
                hasEndpoint = false;
                int x = lastCommand.ToX, y = lastCommand.ToY;
                var channel = lastCommand.Channel;
                int target = puzzle.Target[(y * model.Width + x) * 3 + (int)channel];
                int delta = target - model.GetChannel(x, y, channel);
                if (delta != 0 && Math.Abs(delta) <= SnapRadius && model.Add(x, y, channel, delta))
                {
                    strokeChanged = true;
                    Changed?.Invoke(new PixelRegion(x, y, 1, 1));
                }
            }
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
            if (command.Size < 1 || (!command.ReplaceColor && command.Amount == 0) || command.Size > Math.Max(model.Width, model.Height))
                throw new ArgumentOutOfRangeException(nameof(command));
            if (command.ReplaceColor && (command.Color.R > model.Maximum || command.Color.G > model.Maximum || command.Color.B > model.Maximum))
                throw new ArgumentOutOfRangeException(nameof(command));
            int low = (command.Size - 1) / 2, high = command.Size / 2;
            int minX = Math.Max(0, Math.Min(command.FromX, command.ToX) - low);
            int minY = Math.Max(0, Math.Min(command.FromY, command.ToY) - low);
            int maxX = Math.Min(model.Width - 1, Math.Max(command.FromX, command.ToX) + high);
            int maxY = Math.Min(model.Height - 1, Math.Max(command.FromY, command.ToY) + high);
            if (++generation == 0) { Array.Clear(visited, 0, visited.Length); generation = 1; }
            int cx = command.FromX, cy = command.FromY;
            int dx = Math.Abs(command.ToX - cx), dy = -Math.Abs(command.ToY - cy);
            int sx = cx < command.ToX ? 1 : -1, sy = cy < command.ToY ? 1 : -1;
            int error = dx + dy;
            bool changed = false;
            // Bresenham pixel path + square stamps. Overlap within one command never adds twice.
            while (true)
            {
                for (int y = Math.Max(0, cy - low); y <= Math.Min(model.Height - 1, cy + high); y++)
                for (int x = Math.Max(0, cx - low); x <= Math.Min(model.Width - 1, cx + high); x++)
                {
                    int index = y * model.Width + x;
                    if (visited[index] == generation) continue;
                    visited[index] = generation;
                    changed |= model.MarkPainted(x, y);
                    changed |= command.ReplaceColor
                        ? model.SetRgb(x, y, command.Color.R, command.Color.G, command.Color.B)
                        : model.Add(x, y, command.Channel, command.Amount);
                }
                if (cx == command.ToX && cy == command.ToY) break;
                int twice = 2 * error;
                if (twice >= dy) { error += dy; cx += sx; }
                if (twice <= dx) { error += dx; cy += sy; }
            }
            hasEndpoint = puzzle != null && !command.ReplaceColor;
            if (hasEndpoint) lastCommand = command;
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
