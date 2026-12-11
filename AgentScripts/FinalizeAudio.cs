using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using RGBPixelCanvas.Audio;

public static class FinalizeAudio
{
    public static string Configure()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop play first");
        AssetDatabase.Refresh();
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[]{"Assets/Game/Sound/Music"}))
        {
            var clipPath = AssetDatabase.GUIDToAssetPath(guid);
            if (clipPath.EndsWith("victory_reveal.mp3", StringComparison.OrdinalIgnoreCase)) continue;
            var importer = (AudioImporter)AssetImporter.GetAtPath(clipPath);
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
        const string path = "Assets/Game/Prefabs/GameAudio.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (!root.GetComponent<AudioListener>()) root.AddComponent<AudioListener>();
            var so = new SerializedObject(root.GetComponent<GameAudio>());
            so.FindProperty("uiClick").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Sound/SFX/UiClickTrimmed.wav");
            so.FindProperty("colorSwitch").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Sound/SFX/ColorSwitchTrimmed.wav");
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        return string.Join("\n",AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/Game/Sound"}).Select(AssetDatabase.GUIDToAssetPath).Select(p=>{var c=AssetDatabase.LoadAssetAtPath<AudioClip>(p); return c.name+": "+c.loadType+" "+c.length+"s";}));
    }
}
