using System.IO;
using System.Linq;
using RGBPixelCanvas.Tests;
using RGBPixelCanvas.UI;
using RGBPixelCanvas.Audio;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class BuildVictoryGym
{
    const string BrushScene = "Assets/Game/Scenes/BrushGym.unity";
    const string PrefabPath = "Assets/Game/Prefabs/UI/VictoryWindow.prefab";
    const string GymScene = "Assets/Game/Tests/Victory/VictoryGym.unity";
    static readonly Color Gold = new Color32(226, 161, 61, 255);
    static readonly Color Brass = new Color32(190, 113, 31, 255);
    static readonly Color DeepBrown = new Color32(53, 30, 23, 255);

    public static object Run()
    {
        Directory.CreateDirectory("Assets/Game/Prefabs/UI");
        Directory.CreateDirectory("Assets/Game/Tests/Victory");
        ConfigureVictoryAudio();
        var scene = EditorSceneManager.OpenScene(BrushScene, OpenSceneMode.Single);
        var view = Object.FindFirstObjectByType<VictoryView>(FindObjectsInactive.Include);
        if (!view) throw new System.InvalidOperationException("VictoryView not found in BrushGym.");
        AddEffects(view);
        WireBrushController();
        if (PrefabUtility.IsPartOfPrefabInstance(view.gameObject))
            PrefabUtility.ApplyPrefabInstance(view.gameObject, InteractionMode.AutomatedAction);
        else
            PrefabUtility.SaveAsPrefabAssetAndConnect(view.gameObject, PrefabPath, InteractionMode.AutomatedAction);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        CreateGymScene();
        EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(x => x.path != GymScene).ToArray();
        AssetDatabase.SaveAssets();
        return new { prefab = PrefabPath, scene = GymScene, excludedFromBuild = true };
    }

    static void ConfigureVictoryAudio()
    {
        const string revealPath = "Assets/Game/Sound/Music/victory_reveal.mp3";
        const string dustPath = "Assets/Game/Sound/SFX/gold_dust.mp3";
        ConfigureImmediateClip(revealPath);
        ConfigureImmediateClip(dustPath);

        const string audioPrefabPath = "Assets/Game/Prefabs/GameAudio.prefab";
        var root = PrefabUtility.LoadPrefabContents(audioPrefabPath);
        try
        {
            var audio = root.GetComponent<GameAudio>();
            if (!audio) throw new System.InvalidOperationException("GameAudio component not found.");
            var revealSource = GetOrCreateAudioSource(root.transform, "VictoryRevealSource");
            var dustSource = GetOrCreateAudioSource(root.transform, "GoldDustSource");
            var so = new SerializedObject(audio);
            Assign(so, "victoryReveal", AssetDatabase.LoadAssetAtPath<AudioClip>(revealPath));
            Assign(so, "goldDust", AssetDatabase.LoadAssetAtPath<AudioClip>(dustPath));
            Assign(so, "victoryRevealSource", revealSource);
            Assign(so, "goldDustSource", dustSource);
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, audioPrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void ConfigureImmediateClip(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as AudioImporter;
        if (!importer) throw new System.InvalidOperationException($"Audio clip not imported: {path}");
        var settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = .75f;
        settings.preloadAudioData = true;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
    }

    static AudioSource GetOrCreateAudioSource(Transform root, string name)
    {
        var child = root.Find(name);
        if (!child)
        {
            var go = new GameObject(name);
            child = go.transform; child.SetParent(root, false);
        }
        var source = child.GetComponent<AudioSource>();
        if (!source) source = child.gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false; source.loop = false; source.spatialBlend = 0;
        return source;
    }

    static void WireBrushController()
    {
        var brush = Object.FindFirstObjectByType<BrushGymController>(FindObjectsInactive.Include);
        if (!brush) return;
        var so = new SerializedObject(brush);
        so.FindProperty("navigationInput").objectReferenceValue = Object.FindFirstObjectByType<RGBPixelCanvas.Input.CanvasNavigationInput>(FindObjectsInactive.Include);
        so.FindProperty("referencePreview").objectReferenceValue = Object.FindFirstObjectByType<ReferencePreviewController>(FindObjectsInactive.Include);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AddEffects(VictoryView view)
    {
        var so = new SerializedObject(view);
        var root = (RectTransform)view.transform;
        var panel = (RectTransform)so.FindProperty("panel").objectReferenceValue;
        var gallery = (Button)so.FindProperty("galleryButton").objectReferenceValue;
        var menu = (Button)so.FindProperty("menuButton").objectReferenceValue;
        foreach (var transform in root.GetComponentsInChildren<Transform>(true)
                     .Where(x => x != root && (x.name == "CelebrationLayer" || x.name == "VictoryGlints" ||
                         x.name == "ReferencePolish" || x.name == "SealRingReveal" || x.name == "SealFinalSpark" ||
                         x.name == "FrameShimmer" || x.name == "CompletionFlash" || x.name == "LightSweep")).ToArray())
            if (transform) Object.DestroyImmediate(transform.gameObject);
        var legacySealSpark = panel.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "SealSparkle");
        if (legacySealSpark) legacySealSpark.gameObject.SetActive(false);

        panel.sizeDelta = new Vector2(900, 560);
        var panelImage = panel.GetComponent<Image>();
        if (panelImage) panelImage.color = DeepBrown;
        var panelShadow = panel.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "PanelShadow");
        if (panelShadow && panelShadow.TryGetComponent(out Image shadowImage)) shadowImage.color = new Color32(5, 6, 9, 190);
        SetNamedImage(panel, "Content", new Color32(53, 30, 23, 255));
        SetNamedImage(panel, "BorderGap", new Color32(31, 15, 11, 255));
        SetNamedImage(panel, "InnerBorder", new Color32(211, 139, 43, 210));
        SetNamedImage(panel, "Ornament", new Color32(230, 159, 61, 255));
        SetNamedImage(panel, "OrnamentLineLeft", new Color32(222, 150, 53, 205));
        SetNamedImage(panel, "OrnamentLineRight", new Color32(222, 150, 53, 205));
        SetNamedImage(panel, "CompletionSeal", new Color32(224, 153, 55, 255));
        SetNamedImage(panel, "SealFill", new Color32(58, 31, 18, 255));

        var polish = Rect("ReferencePolish", panel, Vector2.zero, Vector2.zero);
        Stretch(polish); polish.SetSiblingIndex(0);
        Border(polish, "OuterFrame", 7, 18, new Color32(105, 54, 18, 255));
        Border(polish, "OuterGold", 2, 24, new Color32(222, 143, 38, 255));
        Border(polish, "InnerFrame", 2, 34, new Color32(173, 91, 22, 240));
        Border(polish, "InnerHighlight", 1, 39, new Color32(255, 202, 91, 180));
        Image("TopWarmth", polish, new Vector2(720, 1), new Vector2(0, 230), new Color32(245, 169, 57, 125));
        Image("BottomWarmth", polish, new Vector2(620, 1), new Vector2(0, -224), new Color32(145, 71, 20, 140));

        var layer = Rect("CelebrationLayer", root, Vector2.zero, Vector2.zero);
        Stretch(layer); layer.SetSiblingIndex(1);
        var flash = Image("CompletionFlash", layer, new Vector2(56, 56), new Vector2(0, 96), new Color32(255, 194, 79, 0));
        flash.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        var sweep = Image("LightSweep", layer, new Vector2(1, 1), Vector2.zero, Color.clear);

        var glintLayer = Rect("VictoryGlints", root, Vector2.zero, Vector2.zero);
        Stretch(glintLayer); glintLayer.SetAsLastSibling();
        var glintPositions = new[] { new Vector2(-610, 245), new Vector2(590, 290), new Vector2(-650, -210),
            new Vector2(625, -255), new Vector2(-430, 365), new Vector2(455, 375) };
        for (int i = 0; i < glintPositions.Length; i++) CreateGlint(glintLayer, i, glintPositions[i], i % 2 == 0 ? 34 : 24);

        var seal = Image("SealRingReveal", panel, new Vector2(126, 126), new Vector2(0, 122), new Color(Gold.r, Gold.g, Gold.b, 0));
        seal.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        seal.type = UnityEngine.UI.Image.Type.Filled; seal.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360; seal.fillOrigin = 2; seal.fillClockwise = true;
        seal.rectTransform.SetSiblingIndex(1);
        var sealInner = Image("SealInnerDark", polish, new Vector2(112, 112), new Vector2(0, 122), new Color32(58, 31, 18, 255));
        sealInner.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        var sealHalo = Image("SealOuterHalo", polish, new Vector2(142, 142), new Vector2(0, 122), new Color32(211, 125, 29, 135));
        sealHalo.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"); sealHalo.rectTransform.SetSiblingIndex(0);
        CreateLaurel(polish, -1); CreateLaurel(polish, 1);
        var spark = Image("SealFinalSpark", panel, new Vector2(1, 1), Vector2.zero, Color.clear);
        var shimmer = Image("FrameShimmer", panel, new Vector2(1, 1), Vector2.zero, Color.clear);

        var buttonRoot = (RectTransform)gallery.transform.parent;
        if (menu.transform.parent != gallery.transform.parent) buttonRoot = (RectTransform)gallery.transform.parent.parent;
        var buttonGroup = buttonRoot.GetComponent<CanvasGroup>() ?? buttonRoot.gameObject.AddComponent<CanvasGroup>();
        StyleButton(gallery, true); StyleButton(menu, false);
        foreach (var text in panel.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.name == "Title") { text.color = new Color32(255, 232, 190, 255); text.fontSize = 46; text.fontStyle = FontStyles.Bold; }
            else if (text.name == "Subtitle") { text.color = new Color32(235, 197, 149, 255); text.fontSize = 20; text.fontStyle = FontStyles.Normal; }
            else if (text.name == "Percent")
            {
                text.text = "100%"; text.color = new Color32(255, 218, 145, 255); text.fontSize = 30;
                text.fontStyle = FontStyles.Bold; text.textWrappingMode = TextWrappingModes.NoWrap; text.rectTransform.sizeDelta = new Vector2(150, 56);
            }
        }
        Assign(so, "celebrationLayer", layer); Assign(so, "completionFlash", flash); Assign(so, "lightSweep", sweep);
        Assign(so, "glintLayer", glintLayer);
        Assign(so, "sealRing", seal); Assign(so, "sealSpark", spark); Assign(so, "frameShimmer", shimmer);
        Assign(so, "buttonRoot", buttonRoot); Assign(so, "buttonGroup", buttonGroup);
        so.FindProperty("particleCount").intValue = 44;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Border(RectTransform parent, string name, float thickness, float inset, Color color)
    {
        var top = Image(name + "Top", parent, Vector2.zero, Vector2.zero, color); Pin(top.rectTransform, inset, inset, true, thickness);
        var bottom = Image(name + "Bottom", parent, Vector2.zero, Vector2.zero, color); Pin(bottom.rectTransform, inset, inset, false, thickness);
        var left = Image(name + "Left", parent, Vector2.zero, Vector2.zero, color); PinSide(left.rectTransform, inset, inset, true, thickness);
        var right = Image(name + "Right", parent, Vector2.zero, Vector2.zero, color); PinSide(right.rectTransform, inset, inset, false, thickness);
    }

    static void Pin(RectTransform rect, float side, float edge, bool top, float thickness)
    {
        rect.anchorMin = new Vector2(0, top ? 1 : 0); rect.anchorMax = new Vector2(1, top ? 1 : 0);
        rect.pivot = new Vector2(.5f, top ? 1 : 0); rect.offsetMin = new Vector2(side, top ? -thickness : edge);
        rect.offsetMax = new Vector2(-side, top ? -edge : edge + thickness);
    }

    static void PinSide(RectTransform rect, float edge, float vertical, bool left, float thickness)
    {
        rect.anchorMin = new Vector2(left ? 0 : 1, 0); rect.anchorMax = new Vector2(left ? 0 : 1, 1);
        rect.pivot = new Vector2(left ? 0 : 1, .5f); rect.offsetMin = new Vector2(left ? edge : -edge - thickness, vertical);
        rect.offsetMax = new Vector2(left ? edge + thickness : -edge, -vertical);
    }

    static void CreateGlint(RectTransform parent, int index, Vector2 pos, float size)
    {
        var root = Rect($"Glint_{index:00}", parent, new Vector2(size, size), pos);
        var group = root.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0;
        Image("Horizontal", root, new Vector2(size, 2), Vector2.zero, new Color32(255, 222, 146, 255));
        Image("Vertical", root, new Vector2(2, size), Vector2.zero, new Color32(255, 222, 146, 255));
    }

    static void CreateLaurel(RectTransform parent, int direction)
    {
        for (int i = 0; i < 5; i++)
        {
            var leaf = Image($"Laurel_{direction}_{i}", parent, new Vector2(20, 8),
                new Vector2(direction * (72 + i * 7), 92 + i * 14), new Color32(173, 120, 52, 205));
            leaf.color = new Color32(181, 104, 30, 225); leaf.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            leaf.rectTransform.localRotation = Quaternion.Euler(0, 0, direction * (38 - i * 4));
        }
    }

    static void StyleButton(Button button, bool primary)
    {
        var image = button.GetComponent<Image>();
        if (image) image.color = primary ? new Color32(196, 126, 38, 255) : new Color32(29, 20, 18, 255);
        var fill = button.GetComponentsInChildren<Image>(true).FirstOrDefault(x => x.name == "Fill");
        if (fill) fill.color = primary ? new Color32(205, 137, 48, 255) : new Color32(31, 22, 20, 255);
        var outline = button.GetComponent<Outline>() ?? button.gameObject.AddComponent<Outline>();
        outline.effectColor = primary ? new Color32(255, 205, 103, 210) : new Color32(205, 128, 37, 245);
        outline.effectDistance = new Vector2(2, -2);
        var shadow = button.GetComponent<Shadow>() ?? button.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color32(0, 0, 0, 120); shadow.effectDistance = new Vector2(0, -4);
        var label = button.GetComponentInChildren<TMP_Text>(true);
        if (label) { label.color = primary ? new Color32(255, 230, 181, 255) : new Color32(255, 220, 154, 255); label.fontStyle = FontStyles.Bold; }
    }

    static void SetNamedImage(Transform root, string name, Color color)
    {
        var image = root.GetComponentsInChildren<Image>(true).FirstOrDefault(x => x.name == name);
        if (image) image.color = color;
    }

    static void CreateGymScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var audioPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/GameAudio.prefab");
        var audioInstance = (GameObject)PrefabUtility.InstantiatePrefab(audioPrefab, scene);
        audioInstance.name = "GameAudio";
        var audioObject = new SerializedObject(audioInstance.GetComponent<GameAudio>());
        audioObject.FindProperty("playMusic").boolValue = false;
        audioObject.ApplyModifiedPropertiesWithoutUndo();
        var canvasGo = new GameObject("VictoryGymCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
        var canvasRect = (RectTransform)canvasGo.transform;
        Image("Backdrop", canvasRect, Vector2.zero, Vector2.zero, new Color32(17, 24, 35, 255), true);
        var board = Image("CompletedPainting", canvasRect, new Vector2(720, 720), new Vector2(0, -10), new Color32(32, 45, 59, 255));
        var outline = board.gameObject.AddComponent<Outline>(); outline.effectColor = Gold; outline.effectDistance = new Vector2(6, -6);
        Text("PreviewLabel", canvasRect, "VICTORY GYM  ·  SPACE / R — REPLAY  ·  2 — FINAL  ·  3 — VFX FREEZE", 24, new Vector2(0, 475), new Vector2(1300, 50), new Color32(191, 203, 211, 255));
        Text("PaintingMark", board.rectTransform, "100%\nRGB", 118, Vector2.zero, new Vector2(500, 300), new Color32(232, 183, 74, 255));

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = "VictoryWindow";
        var rect = (RectTransform)instance.transform; rect.SetParent(canvasRect, false); Stretch(rect); instance.SetActive(true);
        var harness = canvasGo.AddComponent<VictoryGymController>();
        var hso = new SerializedObject(harness); hso.FindProperty("victoryView").objectReferenceValue = instance.GetComponent<VictoryView>(); hso.ApplyModifiedPropertiesWithoutUndo();
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        EditorSceneManager.SaveScene(scene, GymScene);
    }

    static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform)); var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false); rect.sizeDelta = size; rect.anchoredPosition = pos; return rect;
    }

    static Image Image(string name, Transform parent, Vector2 size, Vector2 pos, Color color, bool stretch = false)
    {
        var rect = Rect(name, parent, size, pos); var image = rect.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = false;
        if (stretch) Stretch(rect); return image;
    }

    static TMP_Text Text(string name, Transform parent, string value, float size, Vector2 pos, Vector2 dimensions, Color color)
    {
        var rect = Rect(name, parent, dimensions, pos); var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = value; text.fontSize = size; text.color = color; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false; return text;
    }

    static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    static void Assign(SerializedObject so, string name, Object value) => so.FindProperty(name).objectReferenceValue = value;
}
