using System;
using RGBPixelCanvas.Canvas;
using RGBPixelCanvas.Input;
using RGBPixelCanvas.Painting;
using UnityEngine;

namespace RGBPixelCanvas.UI
{
    public sealed class BrushPresenter : IDisposable
    {
        private readonly RgbCanvasModel model;
        private readonly IPaintCommandProcessor processor;
        private readonly CanvasPointerInput input;
        private readonly BrushPaletteView palette;
        private readonly BrushSettings settings;
        private readonly PaintCadence cadence;
        private Vector2Int previous;
        private int pathVersion, sizeIndex = 1;
        private bool drawing;
        private PaintChannel channel = PaintChannel.Blue;
        public BrushPresenter(RgbCanvasModel model, IPaintCommandProcessor processor,
            CanvasPointerInput input, BrushPaletteView palette, BrushSettings settings)
        {
            this.model = model; this.processor = processor; this.input = input;
            this.palette = palette; this.settings = settings;
            cadence = new PaintCadence(settings.ImpactsPerSecond);
            input.StrokeStarted += Begin;
            input.StrokeEnded += End;
            palette.ChannelRequested += SelectChannel;
            palette.SizeRequested += ChangeSize;
            palette.UndoRequested += Undo;
            RefreshPalette();
        }
        private void Begin(Vector2 normalized)
        {
            processor.BeginStroke(); cadence.Reset(); drawing = true;
            previous = Pixel(normalized); pathVersion = input.PathVersion;
            Paint(previous, previous);
        }
        public void Tick(float seconds)
        {
            if (!drawing) return;
            if (!input.IsInside) { cadence.Reset(); return; }
            var current = Pixel(input.Position);
            if (pathVersion != input.PathVersion)
            { previous = current; pathVersion = input.PathVersion; cadence.Reset(); }
            int count = cadence.Advance(Math.Min(seconds, .25f));
            var start = previous;
            for (int i = 1; i <= count; i++)
            {
                var next = Vector2Int.RoundToInt(Vector2.Lerp(start, current, i / (float)count));
                Paint(previous, next); previous = next;
            }
        }
        private Vector2Int Pixel(Vector2 normalized) => new Vector2Int(
            Mathf.Clamp((int)(normalized.x * model.Width), 0, model.Width - 1),
            Mathf.Clamp((int)(normalized.y * model.Height), 0, model.Height - 1));
        private void Paint(Vector2Int from, Vector2Int to)
        {
            int radius = Mathf.Max(1, settings.Radius * (sizeIndex + 1) / 2);
            processor.Execute(new PaintStrokeCommand(from.x, from.y, to.x, to.y, radius, channel, settings.Amount));
        }
        private void End()
        {
            if (!drawing) return;
            var current = Pixel(input.Position);
            if (input.IsInside && pathVersion == input.PathVersion && previous != current)
                Paint(previous, current);
            drawing = false; processor.EndStroke(); RefreshPalette();
        }
        private void SelectChannel(PaintChannel value)
        { input.CancelStroke(); channel = value; RefreshPalette(); }
        private void ChangeSize()
        { input.CancelStroke(); sizeIndex = (sizeIndex + 1) % 3; RefreshPalette(); }
        private void Undo()
        { input.CancelStroke(); processor.Undo(); RefreshPalette(); }
        private void RefreshPalette() => palette.Show(channel, processor.CanUndo, sizeIndex);
        public void Dispose()
        {
            End();
            input.StrokeStarted -= Begin; input.StrokeEnded -= End;
            palette.ChannelRequested -= SelectChannel;
            palette.SizeRequested -= ChangeSize; palette.UndoRequested -= Undo;
        }
    }
}
