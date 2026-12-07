using System;
using System.IO;
using RGBPixelCanvas.Canvas;
using UnityEngine;

namespace RGBPixelCanvas.Painting
{
    [Serializable]
    public sealed class GameProgress
    {
        public int version = 1;
        public int width, height;
        public Color32[] reference;
        public int[] channels;

        public bool IsValid()
        {
            if (version != 1 || width < 1 || height < 1 || width > 2048 || height > 2048) return false;
            int count = width * height;
            if (reference == null || reference.Length != count || channels == null || channels.Length != count * 3) return false;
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
            return model;
        }

        public void Capture(RgbCanvasModel model)
        {
            if (model.Width != width || model.Height != height || model.Maximum != 100) throw new ArgumentException("Canvas mismatch");
            for (int i = 0; i < channels.Length; i++) channels[i] = model.Channels[i];
        }
    }

    public sealed class ProgressRepository
    {
        private readonly string path;
        public ProgressRepository(string path) => this.path = path;
        public static ProgressRepository Local => new ProgressRepository(Path.Combine(Application.persistentDataPath, "progress-v1.json"));

        public bool TryLoad(out GameProgress progress)
        {
            return TryRead(path, out progress) || TryRead(path + ".bak", out progress);
        }

        private static bool TryRead(string file, out GameProgress progress)
        {
            progress = null;
            try
            {
                if (!File.Exists(file) || new FileInfo(file).Length > 200000000) return false;
                var candidate = JsonUtility.FromJson<GameProgress>(File.ReadAllText(file));
                if (candidate == null || !candidate.IsValid()) return false;
                progress = candidate;
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { return false; }
        }

        public void Save(GameProgress progress)
        {
            if (progress == null || !progress.IsValid()) throw new ArgumentException("Invalid progress");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(progress));
            if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
            else File.Move(temporary, path);
        }
    }
}
