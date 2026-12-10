using System;
using RGBPixelCanvas.Canvas;

namespace RGBPixelCanvas.Painting
{
    public sealed class GameProgress
    {
        public PuzzleDefinition Puzzle { get; }
        public string SessionId { get; }
        public int width => Puzzle.Width;
        public int height => Puzzle.Height;
        public int[] channels;
        public MixedPalette Palette { get; } = new MixedPalette();
        public PixelHints Hints { get; } = new PixelHints();
        public byte[] Painted { get; private set; }
        public GameProgress(PuzzleDefinition puzzle, string sessionId = null)
        {
            Puzzle = puzzle ?? throw new ArgumentNullException(nameof(puzzle));
            SessionId = sessionId ?? Guid.NewGuid().ToString("N");
            channels = new int[width * height * 3];
            Painted = new byte[(width * height + 7) / 8];
        }
        public bool IsValid()
        {
            if (!Guid.TryParseExact(SessionId, "N", out _) || channels == null || channels.Length != width * height * 3) return false;
            foreach (int value in channels) if (value < 0 || value > 100) return false;
            return true;
        }
        public RgbCanvasModel CreateModel()
        {
            if (!IsValid()) throw new ArgumentException("Invalid progress");
            var model = new RgbCanvasModel(width, height, 100);
            var snapshot = new ushort[channels.Length];
            for (int i = 0; i < snapshot.Length; i++) snapshot[i] = (ushort)channels[i];
            model.Restore(snapshot);
            model.RestorePainted(Painted);
            return model;
        }
        public void Capture(RgbCanvasModel model)
        {
            if (model.Width != width || model.Height != height || model.Maximum != 100) throw new ArgumentException("Canvas mismatch");
            for (int i = 0; i < channels.Length; i++) channels[i] = model.Channels[i];
            model.Painted.CopyTo(Painted);
        }
    }
}
