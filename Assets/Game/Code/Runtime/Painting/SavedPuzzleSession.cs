using System;

namespace RGBPixelCanvas.Painting
{
    public sealed class SavedPuzzleSession
    {
        public string SessionId { get; }
        public string PuzzleId { get; }
        public DateTime UpdatedUtc { get; }
        public SavedPuzzleSession(string sessionId, string puzzleId, DateTime updatedUtc)
        { SessionId = sessionId; PuzzleId = puzzleId; UpdatedUtc = updatedUtc; }
    }

    public readonly struct PuzzleCompletion
    {
        public int MatchedPixels { get; }
        public int RequiredPixels { get; }
        public bool IsComplete => MatchedPixels == RequiredPixels;
        public int Percent => RequiredPixels == 0 ? 100 : MatchedPixels * 100 / RequiredPixels;
        private PuzzleCompletion(int matched, int required) { MatchedPixels = matched; RequiredPixels = required; }

        public static PuzzleCompletion Measure(GameProgress progress)
        {
            if (progress == null || !progress.IsValid()) throw new ArgumentException("Invalid progress");
            int matched = 0, required = 0;
            var target = progress.Puzzle.Target;
            for (int i = 0; i < target.Length; i += 3)
            {
                bool targetBlack = target[i] == 0 && target[i+1] == 0 && target[i+2] == 0;
                bool equal = target[i] == progress.channels[i] && target[i+1] == progress.channels[i+1] && target[i+2] == progress.channels[i+2];
                // Untouched black background is already correct, not free progress.
                // Painting it by mistake still prevents completion.
                if (targetBlack && equal) continue;
                required++;
                if (equal) matched++;
            }
            return new PuzzleCompletion(matched, required);
        }
    }
}
