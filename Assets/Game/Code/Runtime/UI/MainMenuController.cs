using RGBPixelCanvas.Painting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Localization;
using TMPro;

namespace RGBPixelCanvas.UI
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private PaintingLevel firstLevel;
        [SerializeField] private Button newGameButton, continueButton;
        [SerializeField] private TMP_Text status;
        private readonly LocalizedString saveError = new LocalizedString("UI", "save.error");
        private bool loading;
        public void Quit()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        private void OnEnable()
        {
            newGameButton.onClick.AddListener(NewGame);
            continueButton.onClick.AddListener(Continue);
            continueButton.interactable = ProgressRepository.Local.TryLoad(out _);
        }
        private void OnDisable()
        {
            newGameButton.onClick.RemoveListener(NewGame);
            continueButton.onClick.RemoveListener(Continue);
        }
        public void NewGame()
        {
            if (loading) return;
            Launch(firstLevel.CreateNew());
        }
        public void Continue()
        {
            if (loading) return;
            if (ProgressRepository.Local.TryLoad(out var progress)) Launch(progress);
            else { continueButton.interactable = false; status.text = saveError.GetLocalizedString(); }
        }
        public void Launch(GameProgress progress)
        {
            if (loading) return;
            try { ProgressRepository.Local.Save(progress); }
            catch (System.Exception e) when (e is System.IO.IOException || e is System.UnauthorizedAccessException)
            { status.text = saveError.GetLocalizedString(); return; }
            loading = true;
            GameLaunch.Set(progress);
            SceneManager.LoadScene("BrushGym");
        }
    }
}
