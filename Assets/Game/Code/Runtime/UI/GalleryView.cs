using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RGBPixelCanvas.Painting;
using RGBPixelCanvas.Input;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace RGBPixelCanvas.UI
{
    // Presents paged library data. The repository owns persistence; cards own no game state.
    public sealed class GalleryView : MonoBehaviour
    {
        [SerializeField] private GalleryCatalog catalog;
        [SerializeField] private MainMenuController menu;
        [SerializeField] private PuzzleCreationView creation;
        [SerializeField] private CanvasNavigationInput input;
        [SerializeField] private GameObject overlay, resultOverlay;
        [SerializeField] private Button openCollection, openPersonal, close, collectionTab, personalTab, addImage, resume, previous, next;
        [SerializeField] private Button closeResult, restart;
        [SerializeField] private TMP_Text status, pageLabel, subtitle, resultTitle, restartLabel;
        [SerializeField] private RawImage resultImage;
        [SerializeField] private GalleryCardView[] cards;
        [SerializeField] private Button[] menuButtons;
        private bool[] menuButtonStates;
        private readonly List<Texture2D> thumbnails = new List<Texture2D>();
        private readonly List<Row> rows = new List<Row>();
        private IReadOnlyList<SavedPuzzleSession> sessions;
        private ProgressRepository repository;
        private int page;
        private bool personal, confirmRestart;
        private PuzzleDefinition selectedPuzzle;
        private sealed class Row
        {
            public string TitleKey, PuzzleId;
            public PuzzleDefinition Puzzle;
            public SavedPuzzleSession[] Saves;
        }
        public bool IsOpen => overlay.activeSelf;
        private static string Text(string key) => new LocalizedString("UI", key).GetLocalizedString();
        private void Awake() => repository = ProgressRepository.Local;
        private void OnEnable()
        {
            openCollection.onClick.AddListener(OpenCollection); openPersonal.onClick.AddListener(OpenPersonal);
            collectionTab.onClick.AddListener(OpenCollection); personalTab.onClick.AddListener(OpenPersonal);
            close.onClick.AddListener(Close); addImage.onClick.AddListener(AddImage); resume.onClick.AddListener(ResumeLatest);
            previous.onClick.AddListener(Previous); next.onClick.AddListener(Next);
            closeResult.onClick.AddListener(CloseResult); restart.onClick.AddListener(Restart);
            input.CancelRequested += Cancel;
            LocalizationSettings.SelectedLocaleChanged += LocaleChanged;
        }
        private void OnDisable()
        {
            openCollection.onClick.RemoveListener(OpenCollection); openPersonal.onClick.RemoveListener(OpenPersonal);
            collectionTab.onClick.RemoveListener(OpenCollection); personalTab.onClick.RemoveListener(OpenPersonal);
            close.onClick.RemoveListener(Close); addImage.onClick.RemoveListener(AddImage); resume.onClick.RemoveListener(ResumeLatest);
            previous.onClick.RemoveListener(Previous); next.onClick.RemoveListener(Next);
            closeResult.onClick.RemoveListener(CloseResult); restart.onClick.RemoveListener(Restart);
            input.CancelRequested -= Cancel;
            LocalizationSettings.SelectedLocaleChanged -= LocaleChanged;
            ReleaseThumbnails();
        }
        public void OpenCollection() => Open(false);
        public void OpenPersonal() => Open(true);
        private void Open(bool own)
        {
            if (!IsOpen)
            {
                menuButtonStates = new bool[menuButtons.Length];
                for (int i = 0; i < menuButtons.Length; i++) { menuButtonStates[i] = menuButtons[i].interactable; menuButtons[i].interactable = false; }
            }
            personal = own; page = 0;
            overlay.SetActive(true); overlay.transform.SetAsLastSibling();
            CloseResult();
            rows.Clear(); status.text = string.Empty;
            try
            {
                sessions = repository.ListSessions();
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (var entry in catalog.Entries)
                {
                    var puzzle = entry.CreatePuzzle(); ids.Add(puzzle.Id);
                    if (!own) rows.Add(new Row { Puzzle = puzzle, PuzzleId = puzzle.Id, TitleKey = entry.TitleKey,
                        Saves = sessions.Where(s => s.PuzzleId == puzzle.Id).ToArray() });
                }
                if (own)
                    foreach (var group in sessions.Where(s => !ids.Contains(s.PuzzleId)).GroupBy(s => s.PuzzleId))
                        rows.Add(new Row { PuzzleId = group.Key, TitleKey = "gallery.custom", Saves = group.ToArray() });
                ShowPage();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            { rows.Clear(); ShowPage(); status.text = Text("save.error"); }
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(close.gameObject);
        }
        private void ShowPage()
        {
            ReleaseThumbnails();
            SetTab(collectionTab, !personal); SetTab(personalTab, personal);
            addImage.gameObject.SetActive(personal); resume.gameObject.SetActive(personal);
            resume.interactable = rows.Count > 0;
            subtitle.text = Text(personal ? "gallery.personalHint" : "gallery.collectionHint");
            status.text = rows.Count == 0 ? Text("gallery.empty") : string.Empty;
            int pages = Math.Max(1, (rows.Count + cards.Length - 1) / cards.Length);
            page = Math.Min(page, pages - 1);
            pageLabel.text = (page + 1) + " / " + pages;
            previous.interactable = page > 0; next.interactable = page + 1 < pages;
            previous.gameObject.SetActive(pages > 1); next.gameObject.SetActive(pages > 1); pageLabel.gameObject.SetActive(pages > 1);
            for (int i = 0; i < cards.Length; i++)
            {
                int index = page * cards.Length + i;
                cards[i].gameObject.SetActive(index < rows.Count);
                if (index >= rows.Count) continue;
                Bind(cards[i], rows[index]);
            }
        }
        private bool TrySaved(Row row, out GameProgress progress)
        {
            foreach (var save in row.Saves)
                if (repository.TryLoadSession(save.SessionId, out progress) && progress.Puzzle.Id == row.PuzzleId) return true;
            progress = null; return false;
        }
        private void Bind(GalleryCardView card, Row row)
        {
            bool saved = TrySaved(row, out var progress);
            var puzzle = progress?.Puzzle ?? row.Puzzle;
            if (puzzle == null || (!saved && row.Saves.Length > 0)) { card.gameObject.SetActive(false); status.text = Text("save.error"); return; }
            var completion = saved ? PuzzleCompletion.Measure(progress) : default;
            string title = Text(row.TitleKey);
            if (personal) title += " · " + row.PuzzleId.Substring(0, 6);
            string size = puzzle.Width + " × " + puzzle.Height;
            string state = saved ? string.Format(Text("gallery.progress"), completion.Percent) : Text("gallery.notStarted");
            bool done = saved && completion.IsComplete;
            if (done) state = Text("gallery.complete");
            var texture = Thumbnail(puzzle); thumbnails.Add(texture);
            string id = progress?.SessionId;
            card.Bind(texture, title, size, state, Text(done ? "gallery.view" : saved ? "menu.continue" : "create.start"),
                () => Select(puzzle, id, done, title, texture));
        }
        private void Select(PuzzleDefinition puzzle, string sessionId, bool done, string title, Texture texture)
        {
            if (done)
            {
                selectedPuzzle = puzzle; resultTitle.text = title;
                resultImage.texture = texture;
                float ratio = (float)puzzle.Width / puzzle.Height;
                resultImage.rectTransform.sizeDelta = ratio >= 1 ? new Vector2(560, 560 / ratio) : new Vector2(560 * ratio, 560);
                confirmRestart = false; restartLabel.text = Text("gallery.restart"); resultOverlay.SetActive(true);
                if (EventSystem.current) EventSystem.current.SetSelectedGameObject(closeResult.gameObject);
                return;
            }
            if (sessionId == null) menu.Launch(new GameProgress(puzzle));
            else if (repository.TryLoadSession(sessionId, out var progress)) menu.Launch(progress);
            else status.text = Text("save.error");
        }
        private void ResumeLatest()
        {
            // Personal rows retain repository order: most recently saved puzzle first.
            if (rows.Count == 0) return;
            if (!TrySaved(rows[0], out var progress)) { status.text = Text("save.error"); return; }
            menu.Launch(progress);
        }
        public void ShowSaveError()
        {
            if (!IsOpen) return;
            CloseResult();
            status.text = Text("save.error");
        }
        private void Restart()
        {
            if (!confirmRestart) { confirmRestart = true; restartLabel.text = Text("gallery.confirmRestart"); return; }
            // New session; old snapshots remain on disk, never overwritten by a reset.
            menu.Launch(new GameProgress(selectedPuzzle));
        }
        public void Close()
        {
            CloseResult(); overlay.SetActive(false); ReleaseThumbnails();
            if (menuButtonStates != null)
                for (int i = 0; i < menuButtons.Length; i++) menuButtons[i].interactable = menuButtonStates[i];
            menuButtonStates = null;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject((personal ? openPersonal : openCollection).gameObject);
        }
        private void CloseResult() { resultOverlay.SetActive(false); selectedPuzzle = null; resultImage.texture = null; }
        private void AddImage() => creation.Open();
        private void Previous() { page--; ShowPage(); }
        private void Next() { page++; ShowPage(); }
        private static void SetTab(Button tab, bool active)
        {
            tab.interactable = !active;
            tab.GetComponentInChildren<TMP_Text>().color = active ? new Color32(27,29,33,255) : new Color32(234,222,202,255);
        }
        private void Cancel()
        {
            if (!IsOpen || creation.IsOpen) return;
            if (resultOverlay.activeSelf) CloseResult(); else Close();
        }
        private void LocaleChanged(Locale locale)
        {
            if (!IsOpen) return;
            CloseResult(); ShowPage();
        }
        private void ReleaseThumbnails()
        {
            foreach (var card in cards) if (card) card.Clear();
            foreach (var texture in thumbnails) if (texture) Destroy(texture);
            thumbnails.Clear();
        }
        private static Texture2D Thumbnail(PuzzleDefinition puzzle)
        {
            float scale = Math.Min(1f, 128f / Math.Max(puzzle.Width, puzzle.Height));
            int w = Math.Max(1, (int)(puzzle.Width * scale)), h = Math.Max(1, (int)(puzzle.Height * scale));
            var colors = new Color[w * h]; var target = puzzle.Target;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int p = ((y * puzzle.Height / h) * puzzle.Width + x * puzzle.Width / w) * 3;
                colors[y*w+x] = new Color(target[p]/100f, target[p+1]/100f, target[p+2]/100f, 1);
            }
            var texture = new Texture2D(w,h,TextureFormat.RGBA32,false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels(colors); texture.Apply(false,true); return texture;
        }
    }
}
