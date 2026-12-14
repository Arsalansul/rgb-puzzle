using System;
using System.IO;
using UnityEngine;

namespace RGBPixelCanvas
{
    internal static class GamePreferences
    {
        public static void Save()
        {
            PlayerPrefs.Save();
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                Directory.CreateDirectory(Painting.ProgressRepository.WebRoot);
                var snapshot = new Snapshot
                {
                    music = PlayerPrefs.GetFloat(Audio.GameAudio.MusicVolumeKey, -1),
                    effects = PlayerPrefs.GetFloat(Audio.GameAudio.EffectsVolumeKey, -1),
                    brush = PlayerPrefs.GetInt(UI.BrushStrengthView.PreferenceKey, -1),
                    ratios = PlayerPrefs.GetInt(UI.PixelHoverView.RatiosKey, -1),
                    language = PlayerPrefs.GetString("rgb.language", "")
                };
                File.WriteAllText(Path + ".tmp", JsonUtility.ToJson(snapshot));
                if (File.Exists(Path)) File.Replace(Path + ".tmp", Path, Path + ".bak");
                else File.Move(Path + ".tmp", Path);
            }
            catch (Exception e) { Debug.LogWarning("Cannot persist Web preferences: " + e.Message); }
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private const string Path = Painting.ProgressRepository.WebRoot + "/settings.json";
        [Serializable]
        private class Snapshot
        {
            public float music, effects;
            public int brush, ratios;
            public string language;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Restore()
        {
            foreach (string file in new[] { Path, Path + ".bak" })
            {
                if (!File.Exists(file)) continue;
                try
                {
                    var s = JsonUtility.FromJson<Snapshot>(File.ReadAllText(file));
                    if (s == null) continue;
                    if (s.music >= 0 && s.music <= 1) PlayerPrefs.SetFloat(Audio.GameAudio.MusicVolumeKey, s.music);
                    if (s.effects >= 0 && s.effects <= 1) PlayerPrefs.SetFloat(Audio.GameAudio.EffectsVolumeKey, s.effects);
                    if (s.brush >= 1 && s.brush <= 100) PlayerPrefs.SetInt(UI.BrushStrengthView.PreferenceKey, s.brush);
                    if (s.ratios == 0 || s.ratios == 1) PlayerPrefs.SetInt(UI.PixelHoverView.RatiosKey, s.ratios);
                    if (s.language == "en" || s.language == "ru") PlayerPrefs.SetString("rgb.language", s.language);
                    return;
                }
                catch (Exception e) { Debug.LogWarning("Cannot read Web preferences: " + e.Message); }
            }
        }
#endif
    }
}
