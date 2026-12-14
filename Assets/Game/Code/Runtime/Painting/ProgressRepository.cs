using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RGBPixelCanvas.Painting
{
    // Separate immutable puzzle and session snapshots. A small pointer selects Continue.
    public sealed class ProgressRepository
    {
        private readonly string path;
        private string Root => Path.GetDirectoryName(Path.GetFullPath(path));
        public ProgressRepository(string path) { this.path = path; }
#if UNITY_WEBGL && !UNITY_EDITOR
        internal const string WebRoot = "/idbfs/arsalansul-rgb-puzzle";
        private static ProgressRepository web;
        public static ProgressRepository Local
        {
            get
            {
                if (web != null) return web;
                web = new ProgressRepository(Path.Combine(WebRoot, "progress-v2.json"));
                try { web.ImportWebSessions("/idbfs"); }
                catch (Exception e) { Debug.LogWarning("Web save recovery failed: " + e.Message); }
                return web;
            }
        }
#else
        public static ProgressRepository Local => new ProgressRepository(Path.Combine(Application.persistentDataPath, "progress-v2.json"));
#endif

        // Unity mounts all URL hashes under the same IDBFS root. Never move or delete originals.
        public void ImportWebSessions(string mount)
        {
            var candidates = new List<(ProgressRepository source, SavedPuzzleSession item)>();
            foreach (string folder in Directory.EnumerateDirectories(mount))
            {
                if (!Guid.TryParseExact(Path.GetFileName(folder), "N", out _)) continue;
                var source = new ProgressRepository(Path.Combine(folder, "progress-v2.json"));
                if (!File.Exists(source.path) && !File.Exists(source.path + ".bak")) continue;
                candidates.AddRange(source.ListSessions().Select(item => (source, item)));
            }

            // Existing saves take priority, including when a previous import was interrupted.
            bool select = !TryLoad(out _);
            foreach (var candidate in candidates.OrderByDescending(c => c.item.UpdatedUtc))
            {
                string id = candidate.item.SessionId;
                string file = Path.Combine(Root, "sessions", id + ".rgb");
                if (File.Exists(file) || File.Exists(file + ".bak")) continue;
                if (!candidate.source.TryLoadSession(id, out var progress)) continue;
                SaveSnapshot(progress);
                File.SetLastWriteTimeUtc(file, candidate.item.UpdatedUtc);
                if (select)
                {
                    SetCurrent(progress);
                    select = false;
                }
            }
        }
        [Serializable] private sealed class Pointer { public int version = 2; public string sessionId; }
        [Serializable] private sealed class Legacy { public int version; public int width, height; public Color32[] reference; public int[] channels; }
        public bool TryLoad(out GameProgress progress)
        {
            if (TryRead(path, out progress) || TryRead(path + ".bak", out progress)) return true;
            if (File.Exists(path) || File.Exists(path + ".bak")) return false;
            string legacy = Path.Combine(Root, "progress-v1.json");
            return TryLegacy(legacy, out progress) || TryLegacy(legacy + ".bak", out progress);
        }
        public bool TryLoadSession(string sessionId, out GameProgress progress)
        {
            progress = null;
            if (!Guid.TryParseExact(sessionId, "N", out _)) return false;
            string file = Path.Combine(Root, "sessions", sessionId + ".rgb");
            return TrySession(file, sessionId, out progress) || TrySession(file + ".bak", sessionId, out progress);
        }

        // Read headers only; browsing a large library must not inflate every canvas.
        // No secondary index to migrate or lose: v2 sessions remain the source of truth.
        public IReadOnlyList<SavedPuzzleSession> ListSessions()
        {
            string folder = Path.Combine(Root, "sessions");
            if (!Directory.Exists(folder)) return Array.Empty<SavedPuzzleSession>();
            var result = new List<SavedPuzzleSession>();
            var ids = Directory.EnumerateFiles(folder, "*.rgb*")
                .Select(file => Path.GetFileName(file).Split('.')[0]).Distinct(StringComparer.Ordinal);
            foreach (string id in ids)
            {
                if (!Guid.TryParseExact(id, "N", out _)) continue;
                string file = Path.Combine(folder, id + ".rgb");
                if (TryHeader(file, id, out var item) || TryHeader(file + ".bak", id, out item)) result.Add(item);
            }
            return result.OrderByDescending(item => item.UpdatedUtc).ThenBy(item => item.SessionId, StringComparer.Ordinal).ToArray();
        }
        private static bool TryHeader(string file, string sessionId, out SavedPuzzleSession item)
        {
            item = null;
            try
            {
                using (var reader = Open(file))
                {
                    int version = reader.ReadInt32();
                    if (version < 2 || version > 4) return false;
                    byte[] hash = reader.ReadBytes(32);
                    if (hash.Length != 32) return false;
                    item = new SavedPuzzleSession(sessionId, BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant(), File.GetLastWriteTimeUtc(file));
                    return true;
                }
            }
            catch (Exception e) when (IsReadFailure(e)) { return false; }
        }
        private bool TryLegacy(string file, out GameProgress progress)
        {
            progress = null;
            try
            {
                if (!File.Exists(file) || new FileInfo(file).Length > 200000000) return false;
                var old = JsonUtility.FromJson<Legacy>(File.ReadAllText(file));
                if (old == null || old.version != 1 || old.width < 1 || old.height < 1 || old.width > 2048 || old.height > 2048) return false;
                var candidate = new GameProgress(PuzzleDefinition.FromColors(old.width, old.height, old.reference)) { channels = old.channels };
                if (!candidate.IsValid()) return false;
                progress = candidate; return true;
            }
            catch (Exception e) when (IsReadFailure(e)) { return false; }
        }
        private bool TryRead(string file, out GameProgress progress)
        {
            progress = null;
            try
            {
                if (!File.Exists(file) || new FileInfo(file).Length > 4096) return false;
                var pointer = JsonUtility.FromJson<Pointer>(File.ReadAllText(file));
                if (pointer == null || pointer.version != 2 || !Guid.TryParseExact(pointer.sessionId, "N", out _)) return false;
                string session = Path.Combine(Root, "sessions", pointer.sessionId + ".rgb");
                return TrySession(session, pointer.sessionId, out progress) || TrySession(session + ".bak", pointer.sessionId, out progress);
            }
            catch (Exception e) when (IsReadFailure(e)) { return false; }
        }
        private bool TrySession(string file, string sessionId, out GameProgress progress)
        {
            progress = null;
            try
            {
                using (var reader = Open(file))
                {
                    int version = reader.ReadInt32();
                    if (version < 2 || version > 4) return false;
                    var idBytes = reader.ReadBytes(32);
                    if (idBytes.Length != 32) return false;
                    string id = BitConverter.ToString(idBytes).Replace("-", "").ToLowerInvariant();
                    var puzzle = ReadPuzzle(Path.Combine(Root, "puzzles", id + ".rgb"));
                    if (puzzle.Id != id) return false;
                    var result = new GameProgress(puzzle, sessionId);
                    for (int i = 0; i < result.channels.Length; i++) result.channels[i] = reader.ReadByte();
                    if (version >= 3)
                    {
                        byte mode = reader.ReadByte();
                        if (mode > 1) return false;
                        result.Palette.SetEnabled(mode == 1);
                        result.Palette.SetActive(ReadColor(reader));
                        for (int i = 0; i < MixedPalette.SlotCount; i++)
                        {
                            byte occupied = reader.ReadByte();
                            if (occupied > 1) return false;
                            if (occupied == 1) result.Palette.RestoreSlot(i, ReadColor(reader));
                        }
                    }
                    if (version >= 4)
                    {
                        result.Hints.Restore(reader.ReadByte(), reader.ReadInt32(), result.width * result.height);
                        byte[] painted = reader.ReadBytes(result.Painted.Length);
                        if (painted.Length != result.Painted.Length) return false;
                        Array.Copy(painted, result.Painted, painted.Length);
                    }
                    if (!result.IsValid() || reader.BaseStream.ReadByte() != -1) return false;
                    progress = result; return true;
                }
            }
            catch (Exception e) when (IsReadFailure(e)) { return false; }
        }
        private static bool IsReadFailure(Exception e) => e is InvalidDataException || e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is OverflowException;
        private static MixedColor ReadColor(BinaryReader reader) => new MixedColor(reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
        private static void WriteColor(BinaryWriter writer, MixedColor color)
        { writer.Write(color.R); writer.Write(color.G); writer.Write(color.B); }
        private static BinaryReader Open(string file) => new BinaryReader(new GZipStream(File.OpenRead(file), CompressionMode.Decompress));
        private static PuzzleDefinition ReadPuzzle(string file)
        {
            using (var reader = Open(file))
            {
                if (reader.ReadInt32() != 2) throw new InvalidDataException("Unknown puzzle version");
                int w = reader.ReadInt32(), h = reader.ReadInt32();
                if (w < 1 || h < 1 || w > 2048 || h > 2048) throw new InvalidDataException("Invalid dimensions");
                var puzzle = new PuzzleDefinition(w, h, reader.ReadBytes(w * h * 3));
                if (reader.BaseStream.ReadByte() != -1) throw new InvalidDataException("Unexpected data");
                return puzzle;
            }
        }
        public void Save(GameProgress progress)
        {
            SaveSnapshot(progress);
            SetCurrent(progress);
        }
        private void SaveSnapshot(GameProgress progress)
        {
            if (progress == null || !progress.IsValid()) throw new ArgumentException("Invalid progress");
            Directory.CreateDirectory(Path.Combine(Root, "puzzles")); Directory.CreateDirectory(Path.Combine(Root, "sessions"));
            string puzzlePath = Path.Combine(Root, "puzzles", progress.Puzzle.Id + ".rgb");
            if (!File.Exists(puzzlePath)) WriteBinary(puzzlePath, writer =>
            {
                writer.Write(2); writer.Write(progress.width); writer.Write(progress.height); writer.Write(progress.Puzzle.Target.ToArray());
            });
            WriteBinary(Path.Combine(Root, "sessions", progress.SessionId + ".rgb"), writer =>
            {
                writer.Write(4);
                for (int i = 0; i < 64; i += 2) writer.Write(Convert.ToByte(progress.Puzzle.Id.Substring(i, 2), 16));
                foreach (int channel in progress.channels) writer.Write((byte)channel);
                writer.Write((byte)(progress.Palette.Enabled ? 1 : 0));
                WriteColor(writer, progress.Palette.Active);
                for (int i = 0; i < MixedPalette.SlotCount; i++)
                {
                    var slot = progress.Palette.GetSlot(i);
                    writer.Write((byte)(slot.HasValue ? 1 : 0));
                    if (slot.HasValue) WriteColor(writer, slot.Value);
                }
                writer.Write((byte)progress.Hints.Remaining);
                writer.Write(progress.Hints.ActivePixel);
                writer.Write(progress.Painted);
            });
        }
        private void SetCurrent(GameProgress progress)
        {
            string json = JsonUtility.ToJson(new Pointer { sessionId = progress.SessionId });
            if (!File.Exists(path) || File.ReadAllText(path) != json)
            { File.WriteAllText(path + ".tmp", json); Replace(path); }
        }
        private static void WriteBinary(string file, Action<BinaryWriter> write)
        {
            using (var writer = new BinaryWriter(new GZipStream(File.Create(file + ".tmp"), System.IO.Compression.CompressionLevel.Optimal))) write(writer);
            Replace(file);
        }
        private static void Replace(string file)
        {
            if (File.Exists(file)) File.Replace(file + ".tmp", file, file + ".bak");
            else File.Move(file + ".tmp", file);
        }
    }
}
