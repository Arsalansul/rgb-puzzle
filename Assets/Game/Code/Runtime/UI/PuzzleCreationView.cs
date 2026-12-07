using System;
using System.IO;
using RGBPixelCanvas.Painting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace RGBPixelCanvas.UI
{
    public sealed class PuzzleCreationView : MonoBehaviour
    {
        [SerializeField] private GameObject overlay;
        [SerializeField] private MainMenuController menu;
        [SerializeField] private Button open, close, browse, load, start;
        [SerializeField] private Button[] presets;
        [SerializeField] private TMP_InputField path, width, height;
        [SerializeField] private Toggle preserveAspect;
        [SerializeField] private Slider cropX, cropY;
        [SerializeField] private RawImage preview;
        [SerializeField] private TMP_Text status, count;
        private readonly IImageFilePicker picker = new ImageFilePicker();
        private Texture2D source, thumbnail;
        private Color32[] pixels;
        private PuzzleDefinition puzzle;
        private bool updating, previewDirty;
        private string errorKey;
        public PuzzleDefinition Preview => puzzle;
        private void OnEnable()
        {
            open.onClick.AddListener(Open); close.onClick.AddListener(Close);
            browse.onClick.AddListener(Browse); load.onClick.AddListener(LoadPath); start.onClick.AddListener(StartPuzzle);
            width.onEndEdit.AddListener(WidthChanged); height.onEndEdit.AddListener(HeightChanged);
            cropX.onValueChanged.AddListener(CropChanged); cropY.onValueChanged.AddListener(CropChanged);
            preserveAspect.onValueChanged.AddListener(AspectChanged);
            presets[0].onClick.AddListener(Preset10); presets[1].onClick.AddListener(Preset16);
            presets[2].onClick.AddListener(Preset32); presets[3].onClick.AddListener(Preset64);
            LocalizationSettings.SelectedLocaleChanged += LocaleChanged;
        }
        private void OnDisable()
        {
            open.onClick.RemoveListener(Open); close.onClick.RemoveListener(Close);
            browse.onClick.RemoveListener(Browse); load.onClick.RemoveListener(LoadPath); start.onClick.RemoveListener(StartPuzzle);
            width.onEndEdit.RemoveListener(WidthChanged); height.onEndEdit.RemoveListener(HeightChanged);
            cropX.onValueChanged.RemoveListener(CropChanged); cropY.onValueChanged.RemoveListener(CropChanged);
            preserveAspect.onValueChanged.RemoveListener(AspectChanged);
            presets[0].onClick.RemoveListener(Preset10); presets[1].onClick.RemoveListener(Preset16);
            presets[2].onClick.RemoveListener(Preset32); presets[3].onClick.RemoveListener(Preset64);
            LocalizationSettings.SelectedLocaleChanged -= LocaleChanged;
        }
        public void Open() { overlay.SetActive(true); overlay.transform.SetAsLastSibling(); preview.enabled = puzzle != null; RefreshText(); }
        public void Close() { overlay.SetActive(false); }
        private static string Text(string key) => new LocalizedString("UI", key).GetLocalizedString();
        private void LocaleChanged(Locale locale) { if (overlay.activeSelf) RefreshText(); }
        private void RefreshText()
        {
            status.text = string.IsNullOrEmpty(errorKey) ? Text("create.hint") : Text(errorKey);
            count.text = puzzle == null ? Text("create.empty") : string.Format(Text("create.count"), puzzle.Width, puzzle.Height, puzzle.Width * puzzle.Height);
            start.interactable = puzzle != null;
        }
        private void Browse()
        {
            try { string selected = picker.Pick(); if (!string.IsNullOrEmpty(selected)) { path.text = selected; LoadPath(); } }
            catch (PlatformNotSupportedException) { errorKey = "create.pathHint"; RefreshText(); }
            catch (IOException) { errorKey = "create.error"; RefreshText(); }
        }
        private void LoadPath() => LoadImage(path.text);
        public void LoadImage(string file)
        {
            try
            {
                var loaded = LocalImageLoader.Load(file.Trim().Trim('"'));
                if (source) Destroy(source); source = loaded; pixels = source.GetPixels32();
                cropX.SetValueWithoutNotify(.5f); cropY.SetValueWithoutNotify(.5f);
                errorKey = null; WidthChanged(width.text);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            { if (source) Destroy(source); source = null; pixels = null; puzzle = null; preview.texture = null; preview.enabled = false; errorKey = "create.error"; RefreshText(); }
        }
        private void WidthChanged(string value) => SizeChanged(true);
        private void HeightChanged(string value) => SizeChanged(false);
        private void AspectChanged(bool value) => SizeChanged(true);
        private void CropChanged(float value) { previewDirty = true; }
        private void LateUpdate() { if (previewDirty && overlay.activeSelf) { previewDirty = false; Rebuild(); } }
        private void SizeChanged(bool widthEdited)
        {
            if (updating) return;
            if (!int.TryParse(width.text, out int w) || !int.TryParse(height.text, out int h) || w < 1 || h < 1 || w > 128 || h > 128)
            { puzzle = null; errorKey = "create.sizeError"; RefreshText(); return; }
            if (source && preserveAspect.isOn)
            {
                if (widthEdited) { h = Math.Max(1, Mathf.RoundToInt(w * (float)source.height / source.width)); if (h > 128) { h = 128; w = Math.Max(1, Mathf.RoundToInt(h * (float)source.width / source.height)); } }
                else { w = Math.Max(1, Mathf.RoundToInt(h * (float)source.width / source.height)); if (w > 128) { w = 128; h = Math.Max(1, Mathf.RoundToInt(w * (float)source.height / source.width)); } }
            }
            updating = true; width.SetTextWithoutNotify(w.ToString()); height.SetTextWithoutNotify(h.ToString()); updating = false;
            Rebuild();
        }
        public void SetSize(int w, int h)
        { preserveAspect.SetIsOnWithoutNotify(false); width.SetTextWithoutNotify(w.ToString()); height.SetTextWithoutNotify(h.ToString()); SizeChanged(true); }
        private void Preset10() => SetSize(10,10);
        private void Preset16() => SetSize(16,16);
        private void Preset32() => SetSize(32,32);
        private void Preset64() => SetSize(64,64);
        private void Rebuild()
        {
            if (!source) { RefreshText(); return; }
            if (!int.TryParse(width.text, out int w) || !int.TryParse(height.text, out int h) || w < 1 || h < 1 || w > 128 || h > 128) return;
            puzzle = ImagePuzzleConverter.Convert(pixels, source.width, source.height, w, h, cropX.value, cropY.value);
            if (thumbnail) Destroy(thumbnail);
            thumbnail = new Texture2D(w,h,TextureFormat.RGBA32,false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            thumbnail.SetPixels(puzzle.DisplayColors()); thumbnail.Apply(false,true); preview.texture = thumbnail; preview.enabled = true;
            preview.rectTransform.sizeDelta = w >= h ? new Vector2(360,360f*h/w) : new Vector2(360f*w/h,360);
            errorKey = null; RefreshText();
        }
        public void StartPuzzle() { if (puzzle != null) menu.Launch(new GameProgress(puzzle)); }
        private void OnDestroy() { if (source) Destroy(source); if (thumbnail) Destroy(thumbnail); }
    }
}
