using RGBPixelCanvas.Canvas;
using RGBPixelCanvas.Input;
using RGBPixelCanvas.Painting;
using UnityEngine;

namespace RGBPixelCanvas.UI
{
    public sealed class BrushGymController : MonoBehaviour
    {
        [SerializeField] private BrushSettings settings;
        [SerializeField] private CanvasTextureView canvasView;
        [SerializeField] private CanvasPointerInput pointerInput;
        [SerializeField] private BrushPaletteView paletteView;
        [SerializeField] private BrushStrengthView strengthView;
        [SerializeField] private EyedropperView eyedropperView;
        [SerializeField] private EyedropperCursor eyedropperCursor;
        [SerializeField] private PixelHintView hintView;
        [SerializeField] private VictoryView victoryView;
        [SerializeField] private CanvasNavigationInput navigationInput;
        [SerializeField] private ReferencePreviewController referencePreview;
        private EyedropperTool eyedropper;
        private RgbCanvasModel model;
        private LocalPaintProcessor processor;
        private BrushPresenter presenter;
        [SerializeField] private PaintingLevel defaultLevel;
        [SerializeField] private TMPro.TMP_Text saveStatus;
        private GameProgress progress;
        private bool dirty;
        private bool completed;
        private float nextSave;
        private readonly UnityEngine.Localization.LocalizedString saveError = new UnityEngine.Localization.LocalizedString("UI", "save.error");

        private void Awake()
        {
            if (!settings || !defaultLevel || !canvasView || !pointerInput || !paletteView || !paletteView.IsConfigured)
            {
                Debug.LogError("BrushGym: assign default level, settings, canvas, pointer input and all palette buttons in Inspector.", this);
                enabled = false;
                return;
            }
            if (victoryView) victoryView.Configure(navigationInput, pointerInput, referencePreview);
            if (strengthView) strengthView.Initialize(settings.ImpactsPerSecond);
            progress = GameLaunch.Consume(defaultLevel);
            model = progress.CreateModel();
            progress.Hints.Refresh(model, progress.Puzzle);
            progress.Hints.Changed += SaveHintChange;
            eyedropper = new EyedropperTool(progress.Palette);
            if (eyedropperCursor) eyedropperCursor.Initialize(eyedropper, paletteView, progress.Palette);
            progress.Palette.Changed += MarkColorDirty;
            if (eyedropperView) eyedropperView.Initialize(progress.Palette, eyedropper);
            processor = new LocalPaintProcessor(model, settings.UndoLimit, progress.Puzzle);
            canvasView.Initialize(model, processor, progress.Puzzle.DisplayColors());
            processor.Changed += MarkDirty;
            if (hintView) hintView.Initialize(progress.Hints, model, progress.Puzzle);
            dirty = true;
            SaveProgress();
        }
        private void OnEnable()
        {
            if (model != null)
            {
                presenter = new BrushPresenter(model, processor, pointerInput, paletteView, settings, progress.Palette, eyedropper);
                if (strengthView)
                {
                    presenter.SetImpactsPerSecond(strengthView.Value);
                    strengthView.Changed += ChangeRate;
                }
                pointerInput.StrokeEnded += SaveAfterStroke;
            }
        }
        private void Update()
        {
            presenter?.Tick(Time.unscaledDeltaTime);
            if (dirty && Time.unscaledTime >= nextSave) SaveProgress();
        }
        private void ChangeRate(int value) => presenter?.SetImpactsPerSecond(value);
        private void MarkDirty(PixelRegion region)
        {
            dirty = true;
            progress.Hints.Refresh(model, progress.Puzzle);
        }
        private void SaveHintChange() { dirty = true; SaveProgress(); }
        private void MarkColorDirty() { dirty = true; }
        private void SaveAfterStroke()
        {
            if (!SaveProgress() || completed) return;
            if (!PuzzleCompletion.Measure(progress).IsComplete) return;
            completed = true;
            if (victoryView) victoryView.Show();
        }
        public bool SaveProgress()
        {
            if (model == null || !dirty) return true;
            try
            {
                progress.Capture(model);
                ProgressRepository.Local.Save(progress);
                dirty = false;
                if (saveStatus) saveStatus.text = string.Empty;
                return true;
            }
            catch (System.Exception e) when (e is System.IO.IOException || e is System.UnauthorizedAccessException)
            {
                if (saveStatus) saveStatus.text = saveError.GetLocalizedString();
                return false;
            }
            finally { nextSave = Time.unscaledTime + 2; }
        }
        public void ReturnToMenu()
        {
            pointerInput.CancelStroke();
            if (SaveProgress()) UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }
        private void OnApplicationPause(bool paused) { if (paused) SaveProgress(); }
        private void OnApplicationQuit() => SaveProgress();
        private void OnDisable()
        {
            pointerInput?.CancelStroke();
            if (strengthView) strengthView.Changed -= ChangeRate;
            presenter?.Dispose(); presenter = null;
            if (pointerInput) pointerInput.StrokeEnded -= SaveAfterStroke;
            SaveProgress();
        }
        private void OnDestroy()
        {
            if (progress != null) progress.Palette.Changed -= MarkColorDirty;
            if (progress != null) progress.Hints.Changed -= SaveHintChange;
            if (processor != null) processor.Changed -= MarkDirty;
            if (canvasView != null) canvasView.Release();
        }
    }
}
