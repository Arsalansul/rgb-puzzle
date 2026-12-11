using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using RGBPixelCanvas.Audio;
using RGBPixelCanvas.UI;

public static class ConfigureAudio
{
    static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo();
    }
    public static string Build()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode first");
        if (SceneManager.GetActiveScene().isDirty) throw new Exception("Save scene changes first");
        var collection = LocalizationEditorSettings.GetStringTableCollection("UI");
        foreach (var table in collection.StringTables)
        {
            table.AddEntry("settings.sounds", table.LocaleIdentifier.Code == "ru" ? "Звуки" : "Sounds");
            EditorUtility.SetDirty(table);
        }
        EditorUtility.SetDirty(collection.SharedData); EditorUtility.SetDirty(collection);
        LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(null, collection);

        const string settingsPath = "Assets/Game/Prefabs/SettingsOverlay.prefab";
        var root = PrefabUtility.LoadPrefabContents(settingsPath);
        try
        {
            Transform Find(string name) => root.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);
            void Position(string name, float y) { var r = (RectTransform)Find(name); r.anchoredPosition = new Vector2(r.anchoredPosition.x, y); }
            if (root.GetComponent<AudioSettingsView>()) throw new Exception("Audio settings already configured");
            var panel = (RectTransform)Find("SettingsPanel"); panel.sizeDelta = new Vector2(740, 560);
            ((RectTransform)Find("PanelFill")).sizeDelta = new Vector2(736, 556);
            Position("SettingsTitle", 216); Position("CloseSettings", 220);
            Position("MusicLabel", 105); Position("MusicPlaceholder", 105); Position("MusicSoon", 105);
            Position("LanguageLabel", -75); Position("RussianLanguage", -75); Position("EnglishLanguage", -75);
            Position("DoneSettings", -212);
            var music = Find("MusicPlaceholder").GetComponent<Slider>(); music.name = "MusicVolume";
            music.interactable = true; music.minValue = 0; music.maxValue = 1; music.wholeNumbers = false;
            var hit = music.gameObject.AddComponent<Image>(); hit.color = Color.clear; hit.raycastTarget = true;
            ((RectTransform)music.transform).sizeDelta = new Vector2(245, 48);
            music.targetGraphic.raycastTarget = true;
            music.targetGraphic.color = new Color32(230, 202, 152, 255);
            var track = music.transform.Find("Track").GetComponent<Image>(); track.color = new Color32(125, 103, 76, 255);
            var value = Find("MusicSoon").GetComponent<TMP_Text>(); value.name = "MusicValue";
            UnityEngine.Object.DestroyImmediate(value.GetComponent<LocalizeStringEvent>());
            value.text = "50%";
            var soundLabel = UnityEngine.Object.Instantiate(Find("MusicLabel").gameObject, Find("PanelFill")); soundLabel.name = "SoundsLabel";
            ((RectTransform)soundLabel.transform).anchoredPosition = new Vector2(-250, 15);
            soundLabel.GetComponent<LocalizeStringEvent>().StringReference = new LocalizedString("UI", "settings.sounds");
            soundLabel.GetComponent<LocalizeStringEvent>().RefreshString();
            var sound = UnityEngine.Object.Instantiate(music, music.transform.parent); sound.name = "EffectsVolume";
            ((RectTransform)sound.transform).anchoredPosition = new Vector2(10, 15);
            var soundValue = UnityEngine.Object.Instantiate(value, value.transform.parent); soundValue.name = "EffectsValue";
            ((RectTransform)soundValue.transform).anchoredPosition = new Vector2(250, 15); soundValue.text = "70%";
            var binding = root.AddComponent<AudioSettingsView>();
            Set(binding, "musicSlider", music); Set(binding, "effectsSlider", sound);
            Set(binding, "musicValue", value); Set(binding, "effectsValue", soundValue);
            foreach (var button in root.GetComponentsInChildren<Button>(true))
                if (!button.GetComponent<UiButtonSound>()) button.gameObject.AddComponent<UiButtonSound>();
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, settingsPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        const string audioPath = "Assets/Game/Prefabs/GameAudio.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(audioPath)) throw new Exception("Audio prefab already exists");
        var go = new GameObject("GameAudio");
        try
        {
            AudioSource Source(string name)
            {
                var child = new GameObject(name); child.transform.SetParent(go.transform);
                var source = child.AddComponent<AudioSource>(); source.playOnAwake = false; source.loop = false;
                source.spatialBlend = 0; source.volume = 0; return source;
            }
            var audio = go.AddComponent<GameAudio>();
            go.AddComponent<AudioListener>();
            Set(audio, "musicA", Source("MusicA")); Set(audio, "musicB", Source("MusicB")); Set(audio, "effects", Source("Effects"));
            var clips = AssetDatabase.FindAssets("t:AudioClip", new[]{"Assets/Game/Sound/Music"})
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !p.EndsWith("victory_reveal.mp3", System.StringComparison.OrdinalIgnoreCase))
                .OrderBy(p=>p).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();
            var so = new SerializedObject(audio); var list = so.FindProperty("music"); list.arraySize = clips.Length;
            for (int i=0;i<clips.Length;i++) list.GetArrayElementAtIndex(i).objectReferenceValue = clips[i]; so.ApplyModifiedPropertiesWithoutUndo();
            Set(audio, "uiClick", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Sound/SFX/joe_bou_khalil-micro-transient-balloon-burst-a-procedural-sound-design-562337.mp3"));
            Set(audio, "colorSwitch", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Sound/SFX/sumaga123-swith-on-557811.mp3"));
            PrefabUtility.SaveAsPrefabAsset(go, audioPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
        var audioPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(audioPath);
        foreach (var sceneName in new[]{"BrushGym", "MainMenu"})
        {
            var scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/"+sceneName+".unity", OpenSceneMode.Single);
            PrefabUtility.InstantiatePrefab(audioPrefab, scene);
            foreach (var button in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (button.name.Contains("Channel")) continue;
                if (!button.GetComponent<UiButtonSound>()) button.gameObject.AddComponent<UiButtonSound>();
            }
            var palette = UnityEngine.Object.FindAnyObjectByType<BrushPaletteView>();
            if (palette && !palette.GetComponent<PaletteAudioFeedback>()) palette.gameObject.AddComponent<PaletteAudioFeedback>();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        return "Audio prefab wired in both scenes; shared settings now have music and effects sliders";
    }
}
