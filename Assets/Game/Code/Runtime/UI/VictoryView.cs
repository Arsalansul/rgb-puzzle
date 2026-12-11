using System.Collections;
using RGBPixelCanvas.Input;
using RGBPixelCanvas.Painting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RGBPixelCanvas.UI
{
    public sealed class VictoryView : MonoBehaviour
    {
        [SerializeField] private GameObject overlay;
        [SerializeField] private Image dimmer;
        [SerializeField] private RectTransform panel;
        [SerializeField] private CanvasGroup panelGroup;
        [SerializeField] private Button galleryButton, menuButton;
        [SerializeField] private CanvasNavigationInput input;
        [SerializeField] private CanvasPointerInput paintInput;
        [SerializeField] private ReferencePreviewController preview;
        [SerializeField, Range(0, 1)] private float dimmerAlpha = .5f;
        private Coroutine reveal;
        public bool IsOpen => overlay && overlay.activeSelf;

        private void OnEnable()
        {
            galleryButton.onClick.AddListener(OpenGallery);
            menuButton.onClick.AddListener(OpenMenu);
        }

        public void Show()
        {
            if (IsOpen) return;
            if (preview) preview.SetPreview(false);
            if (paintInput) paintInput.SetModalBlocked(true);
            if (input) input.IsSuspended = true;
            overlay.SetActive(true);
            overlay.transform.SetAsLastSibling();
            reveal = StartCoroutine(Reveal());
        }

        private IEnumerator Reveal()
        {
            galleryButton.interactable = menuButton.interactable = false;
            panel.localScale = Vector3.one * .96f;
            panelGroup.alpha = 0;
            var color = dimmer.color;
            color.a = 0;
            dimmer.color = color;
            float elapsed = 0;
            const float duration = .42f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1 - Mathf.Pow(1 - t, 3);
                color.a = dimmerAlpha * eased;
                dimmer.color = color;
                panelGroup.alpha = eased;
                panel.localScale = Vector3.one * Mathf.Lerp(.96f, 1, eased);
                yield return null;
            }
            color.a = dimmerAlpha;
            dimmer.color = color;
            panelGroup.alpha = 1;
            panel.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(.28f);
            galleryButton.interactable = menuButton.interactable = true;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(galleryButton.gameObject);
            reveal = null;
        }

        private void OpenGallery()
        {
            GameLaunch.RequestGallery();
            SceneManager.LoadScene("MainMenu");
        }

        private void OpenMenu() => SceneManager.LoadScene("MainMenu");

        private void OnDisable()
        {
            if (reveal != null) StopCoroutine(reveal);
            reveal = null;
            if (galleryButton) galleryButton.onClick.RemoveListener(OpenGallery);
            if (menuButton) menuButton.onClick.RemoveListener(OpenMenu);
            if (input) input.IsSuspended = false;
            if (paintInput) paintInput.SetModalBlocked(false);
        }
    }
}
