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
        [SerializeField] private CanvasGroup underlyingGallery;
        [SerializeField] private Button open, close, browse, start;
        [SerializeField] private Button rotateLeft, rotateRight;
        [SerializeField] private Button[] presets;
        [SerializeField] private TMP_InputField width, height;
        [SerializeField] private Toggle preserveAspect;
        [SerializeField] private Slider cropX, cropY;
        [SerializeField] private RawImage preview;
        [SerializeField] private TMP_Text status, count;
        private readonly IImageFilePicker picker = new ImageFilePicker();
        private Texture2D source, thumbnail;
        private Color32[] pixels;
        private int sourceWidth, sourceHeight;
        private PuzzleDefinition puzzle;
        private bool updating, previewDirty;
        private string errorKey;
        public PuzzleDefinition Preview => puzzle;
        public bool IsOpen => overlay.activeSelf;
        private void OnEnable()
        {
            if (open) open.onClick.AddListener(Open); close.onClick.AddListener(Close);
            browse.onClick.AddListener(Browse); start.onClick.AddListener(StartPuzzle);
            width.onEndEdit.AddListener(WidthChanged); height.onEndEdit.AddListener(HeightChanged);
            cropX.onValueChanged.AddListener(CropChanged); cropY.onValueChanged.AddListener(CropChanged);
            preserveAspect.onValueChanged.AddListener(AspectChanged);
            presets[0].onClick.AddListener(Preset10); presets[1].onClick.AddListener(Preset16);
            presets[2].onClick.AddListener(Preset32); presets[3].onClick.AddListener(Preset64);
            LocalizationSettings.SelectedLocaleChanged += LocaleChanged;
            if (rotateLeft) rotateLeft.onClick.AddListener(RotateLeft);
            if (rotateRight) rotateRight.onClick.AddListener(RotateRight);
        }
        private void OnDisable()
        {
            if (open) open.onClick.RemoveListener(Open); close.onClick.RemoveListener(Close);
            browse.onClick.RemoveListener(Browse); start.onClick.RemoveListener(StartPuzzle);
            width.onEndEdit.RemoveListener(WidthChanged); height.onEndEdit.RemoveListener(HeightChanged);
            cropX.onValueChanged.RemoveListener(CropChanged); cropY.onValueChanged.RemoveListener(CropChanged);
            preserveAspect.onValueChanged.RemoveListener(AspectChanged);
            presets[0].onClick.RemoveListener(Preset10); presets[1].onClick.RemoveListener(Preset16);
            presets[2].onClick.RemoveListener(Preset32); presets[3].onClick.RemoveListener(Preset64);
            LocalizationSettings.SelectedLocaleChanged -= LocaleChanged;
            if (rotateLeft) rotateLeft.onClick.RemoveListener(RotateLeft);
            if (rotateRight) rotateRight.onClick.RemoveListener(RotateRight);
            SetGalleryInteraction(true);
        }
        public void Open()
        {
            SetGalleryInteraction(false);
            overlay.SetActive(true); overlay.transform.SetAsLastSibling(); preview.enabled = puzzle != null; RefreshText();
            if (UnityEngine.EventSystems.EventSystem.current)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(close.gameObject);
        }
        public void Close() { overlay.SetActive(false); SetGalleryInteraction(true); }
        private void SetGalleryInteraction(bool enabled)
        {
            if (!underlyingGallery) return;
            underlyingGallery.interactable = enabled;
            underlyingGallery.blocksRaycasts = enabled;
        }
        private static string Text(string key) => new LocalizedString("UI", key).GetLocalizedString();
        private void LocaleChanged(Locale locale) { if (overlay.activeSelf) RefreshText(); }
        private void RefreshText()
        {
            status.text = string.IsNullOrEmpty(errorKey) ? Text("create.hint") : Text(errorKey);
            count.text = puzzle == null ? Text("create.empty") : string.Format(Text("create.count"), puzzle.Width, puzzle.Height, puzzle.Width * puzzle.Height);
            start.interactable = puzzle != null;
            if (rotateLeft) rotateLeft.interactable = pixels != null;
            if (rotateRight) rotateRight.interactable = pixels != null;
        }
        private void Browse()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WebImagePicker.Pick(file =>
            {
                if (!this || !isActiveAndEnabled || !IsOpen) return;
                if (file != null) LoadImage(file);
                else { errorKey = "create.error"; RefreshText(); }
            });
#else
            try { string selected = picker.Pick(); if (!string.IsNullOrEmpty(selected)) LoadImage(selected); }
            catch (PlatformNotSupportedException) { errorKey = "create.pickerUnavailable"; RefreshText(); }
            catch (IOException) { errorKey = "create.error"; RefreshText(); }
#endif
        }
        public void LoadImage(string file)
        {
            try
            {
                var loaded = LocalImageLoader.Load(file.Trim().Trim('"'));
                if (source) Destroy(source); source = loaded; pixels = source.GetPixels32();
                sourceWidth = source.width; sourceHeight = source.height;
                cropX.SetValueWithoutNotify(.5f); cropY.SetValueWithoutNotify(.5f);
                errorKey = null; WidthChanged(width.text);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            { if (source) Destroy(source); source = null; pixels = null; puzzle = null; preview.texture = null; preview.enabled = false; errorKey = "create.error"; RefreshText(); }
        }
        private void WidthChanged(string value) => SizeChanged(true);
        public void RotateLeft() => Rotate(false);
        public void RotateRight() => Rotate(true);
        private void Rotate(bool clockwise)
        {
            if (pixels == null) return;
            pixels = ImageRotation.QuarterTurn(pixels, sourceWidth, sourceHeight, clockwise);
            (sourceWidth, sourceHeight) = (sourceHeight, sourceWidth);
            // Keep the crop attached to the same part of the image.
            float x = cropX.value, y = cropY.value;
            cropX.SetValueWithoutNotify(clockwise ? y : 1 - y);
            cropY.SetValueWithoutNotify(clockwise ? 1 - x : x);
            if (preserveAspect.isOn)
            {
                string oldWidth = width.text;
                width.SetTextWithoutNotify(height.text); height.SetTextWithoutNotify(oldWidth);
            }
            previewDirty = false;
            SizeChanged(true);
        }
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
                if (widthEdited) { h = Math.Max(1, Mathf.RoundToInt(w * (float)sourceHeight / sourceWidth)); if (h > 128) { h = 128; w = Math.Max(1, Mathf.RoundToInt(h * (float)sourceWidth / sourceHeight)); } }
                else { w = Math.Max(1, Mathf.RoundToInt(h * (float)sourceWidth / sourceHeight)); if (w > 128) { w = 128; h = Math.Max(1, Mathf.RoundToInt(w * (float)sourceHeight / sourceWidth)); } }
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
            puzzle = ImagePuzzleConverter.Convert(pixels, sourceWidth, sourceHeight, w, h, cropX.value, cropY.value);
            if (thumbnail) Destroy(thumbnail);
            thumbnail = new Texture2D(w,h,TextureFormat.RGBA32,false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            thumbnail.SetPixels(puzzle.DisplayColors()); thumbnail.Apply(false,true); preview.texture = thumbnail; preview.enabled = true;
            preview.rectTransform.sizeDelta = w >= h ? new Vector2(360,360f*h/w) : new Vector2(360f*w/h,360);
            errorKey = null; RefreshText();
        }
        public void ShowSaveError() { if (IsOpen) { errorKey = "save.error"; RefreshText(); } }
        public void StartPuzzle()
        {
            if (puzzle == null) return;
            try
            {
                // Importing the same pixels again must not accidentally reset their progress.
                var repository = ProgressRepository.Local;
                bool hasSavedSession = false;
                foreach (var saved in repository.ListSessions())
                {
                    if (saved.PuzzleId != puzzle.Id) continue;
                    hasSavedSession = true;
                    if (repository.TryLoadSession(saved.SessionId, out var existing))
                    { menu.Launch(existing); return; }
                }
                if (hasSavedSession) { ShowSaveError(); return; }
                menu.Launch(new GameProgress(puzzle));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { ShowSaveError(); }
        }
        private void OnDestroy() { if (source) Destroy(source); if (thumbnail) Destroy(thumbnail); }
    }
}
