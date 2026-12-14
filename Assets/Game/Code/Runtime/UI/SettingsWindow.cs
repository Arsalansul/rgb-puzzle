using System.Collections;
using RGBPixelCanvas.Input;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace RGBPixelCanvas.UI
{
    public sealed class SettingsWindow : MonoBehaviour
    {
        [SerializeField] private GameObject overlay;
        [SerializeField] private Button openButton, closeButton, doneButton, russianButton, englishButton;
        [SerializeField] private CanvasNavigationInput input;
        [SerializeField] private CanvasPointerInput paintInput;
        [SerializeField] private ReferencePreviewController preview;
        [SerializeField] private Color selectedColor = new Color(.36f, .24f, .14f);
        [SerializeField] private Color idleColor = new Color(.17f, .14f, .12f);
        public bool IsOpen => overlay && overlay.activeSelf;
        private LocalizeStringEvent ratioLabel;

        private void Awake()
        {
            var button = Instantiate(doneButton, doneButton.transform.parent);
            button.name = "ColorRatios";
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(0, -144);
            rect.sizeDelta = new Vector2(600, 52);
            foreach (RectTransform child in rect)
                child.sizeDelta += rect.sizeDelta - ((RectTransform)doneButton.transform).sizeDelta;

            ratioLabel = button.GetComponentInChildren<LocalizeStringEvent>(true);
            RefreshRatioLabel();
            button.onClick.AddListener(() =>
            {
                PixelHoverView.ShowRatios = !PixelHoverView.ShowRatios;
                RefreshRatioLabel();
            });
        }

        private void RefreshRatioLabel()
        {
            ratioLabel.StringReference.SetReference("UI",
                PixelHoverView.ShowRatios ? "settings.ratios.on" : "settings.ratios.off");
        }

        private void OnEnable()
        {
            if (openButton) openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            doneButton.onClick.AddListener(Close);
            russianButton.onClick.AddListener(SelectRussian);
            englishButton.onClick.AddListener(SelectEnglish);
            input.CancelRequested += Close;
            LocalizationSettings.SelectedLocaleChanged += RefreshLanguage;
        }

        private IEnumerator Start()
        {
            russianButton.interactable = englishButton.interactable = false;
            yield return LocalizationSettings.InitializationOperation;
            russianButton.interactable = englishButton.interactable = true;
            RefreshLanguage(LocalizationSettings.SelectedLocale);
        }

        public void Open()
        {
            if (paintInput) paintInput.SetModalBlocked(true);
            input.IsSuspended = true;
            if (preview) preview.SetPreview(false);
            overlay.SetActive(true);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
        }

        public void Close()
        {
            if (!IsOpen) return;
            overlay.SetActive(false);
            input.IsSuspended = false;
            if (paintInput) paintInput.SetModalBlocked(false);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            GamePreferences.Save();
        }

        private void SelectRussian() => SelectLanguage("ru");
        private void SelectEnglish() => SelectLanguage("en");
        public void SelectLanguage(string code)
        {
            if (!LocalizationSettings.InitializationOperation.IsDone) return;
            var locale = LocalizationSettings.AvailableLocales.GetLocale(code);
            if (!locale) return;
            LocalizationSettings.SelectedLocale = locale;
#if UNITY_WEBGL && !UNITY_EDITOR
            PlayerPrefs.SetString("rgb.language", code);
            GamePreferences.Save();
#endif
        }

        private void RefreshLanguage(Locale locale)
        {
            if (!russianButton || !englishButton || !russianButton.targetGraphic || !englishButton.targetGraphic) return;
            russianButton.targetGraphic.color = locale && locale.Identifier.Code == "ru" ? selectedColor : idleColor;
            englishButton.targetGraphic.color = locale && locale.Identifier.Code == "en" ? selectedColor : idleColor;
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= RefreshLanguage;
            if (input) { input.CancelRequested -= Close; input.IsSuspended = false; }
            if (paintInput) paintInput.SetModalBlocked(false);
            if (overlay) overlay.SetActive(false);
            if (openButton) openButton.onClick.RemoveListener(Open);
            if (closeButton) closeButton.onClick.RemoveListener(Close);
            if (doneButton) doneButton.onClick.RemoveListener(Close);
            if (russianButton) russianButton.onClick.RemoveListener(SelectRussian);
            if (englishButton) englishButton.onClick.RemoveListener(SelectEnglish);
        }
    }
}
