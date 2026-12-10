using System;
using RGBPixelCanvas.Canvas;

namespace RGBPixelCanvas.Painting
{
    public enum PixelHintResult { Found, Repeated, NoErrors, Exhausted }

    // Per-session authority. No input, rendering or storage dependency.
    public sealed class PixelHints
    {
        public const int InitialCount = 3;
        public int Remaining { get; private set; } = InitialCount;
        public int ActivePixel { get; private set; } = -1;
        public event Action Changed;

        public PixelHintResult Request(RgbCanvasModel model, PuzzleDefinition puzzle)
        {
            Validate(model, puzzle);
            Refresh(model, puzzle);
            if (ActivePixel >= 0) return PixelHintResult.Repeated;
            // Texture rows are bottom-up; search in the player's reading order.
            for (int y = model.Height - 1; y >= 0; y--)
            for (int x = 0; x < model.Width; x++)
            {
                int pixel = y * model.Width + x;
                if (!model.WasPainted(x, y) || Matches(model, puzzle, pixel)) continue;
                if (Remaining == 0) return PixelHintResult.Exhausted;
                Remaining--;
                ActivePixel = pixel;
                Changed?.Invoke();
                return PixelHintResult.Found;
            }
            return PixelHintResult.NoErrors;
        }

        public void Refresh(RgbCanvasModel model, PuzzleDefinition puzzle)
        {
            Validate(model, puzzle);
            if (ActivePixel < 0 || !Matches(model, puzzle, ActivePixel)) return;
            ActivePixel = -1;
            Changed?.Invoke();
        }

        internal void Restore(int remaining, int activePixel, int pixelCount)
        {
            if (remaining < 0 || remaining > InitialCount || activePixel < -1 || activePixel >= pixelCount ||
                (activePixel >= 0 && remaining == InitialCount)) throw new ArgumentException("Invalid hint state");
            Remaining = remaining; ActivePixel = activePixel;
        }

        private static bool Matches(RgbCanvasModel model, PuzzleDefinition puzzle, int pixel)
        {
            int i = pixel * 3;
            return model.Channels[i] == puzzle.Target[i] && model.Channels[i + 1] == puzzle.Target[i + 1] &&
                model.Channels[i + 2] == puzzle.Target[i + 2];
        }
        private static void Validate(RgbCanvasModel model, PuzzleDefinition puzzle)
        {
            if (model == null || puzzle == null || model.Width != puzzle.Width || model.Height != puzzle.Height || model.Maximum != 100)
                throw new ArgumentException("Hint canvas mismatch");
        }
    }
}
