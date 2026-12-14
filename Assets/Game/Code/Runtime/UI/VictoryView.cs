using System;
using System.Collections;
using System.Collections.Generic;
using RGBPixelCanvas.Input;
using RGBPixelCanvas.Painting;
using RGBPixelCanvas.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RGBPixelCanvas.UI
{
    public enum VictoryRevealState { Hidden, Celebrating, Open }

    public sealed class VictoryView : MonoBehaviour
    {
        [SerializeField] private GameObject overlay;
        [SerializeField] private Image dimmer;
        [SerializeField] private RectTransform panel;
        [SerializeField] private CanvasGroup panelGroup;
        [SerializeField] private Button galleryButton, menuButton;
        [SerializeField] private CanvasGroup buttonGroup;
        [SerializeField] private RectTransform buttonRoot, celebrationLayer, glintLayer;
        [SerializeField] private Image completionFlash, lightSweep, sealRing, sealSpark, frameShimmer;
        [SerializeField, Range(0, 1)] private float dimmerAlpha = .58f;
        [SerializeField] private int particleCount = 44;

        private readonly List<RectTransform> particles = new List<RectTransform>();
        private readonly List<CanvasGroup> glints = new List<CanvasGroup>();
        private Vector2[] particleStarts, particleEnds;
        private CanvasNavigationInput input;
        private CanvasPointerInput paintInput;
        private ReferencePreviewController preview;
        private Coroutine reveal;
        private Button collapseButton, restoreButton;
        private bool navigateOnClick = true;

        public VictoryRevealState State { get; private set; } = VictoryRevealState.Hidden;
        public bool IsOpen => State != VictoryRevealState.Hidden;
        public bool IsRevealComplete => State == VictoryRevealState.Open;
        public event Action RevealCompleted;
        public event Action GalleryRequested;
        public event Action MenuRequested;

        public void Configure(CanvasNavigationInput navigationInput, CanvasPointerInput pointerInput,
            ReferencePreviewController referencePreview, bool enableNavigation = true)
        {
            input = navigationInput; paintInput = pointerInput; preview = referencePreview;
            navigateOnClick = enableNavigation;
        }

        private void OnEnable()
        {
            if (galleryButton) galleryButton.onClick.AddListener(OpenGallery);
            if (menuButton) menuButton.onClick.AddListener(OpenMenu);
        }

        public void Show()
        {
            if (IsOpen) return;
            EnsureRuntimeObjects();
            SetModalBlock(true);
            overlay.SetActive(true);
            overlay.transform.SetAsLastSibling();
            State = VictoryRevealState.Celebrating;
            if (GameAudio.Instance) GameAudio.Instance.PlayVictoryCelebration();
            reveal = StartCoroutine(Reveal());
        }

        public void ShowImmediate()
        {
            EnsureRuntimeObjects();
            if (reveal != null) StopCoroutine(reveal);
            SetModalBlock(true); overlay.SetActive(true); ApplyOpenVisuals(); CompleteReveal();
        }

        public void PreviewAt(float time)
        {
            EnsureRuntimeObjects();
            if (reveal != null) StopCoroutine(reveal);
            SetModalBlock(true); overlay.SetActive(true); overlay.transform.SetAsLastSibling();
            State = VictoryRevealState.Celebrating;
            ResetVisuals(); PrepareCelebration(); AnimateFrame(Mathf.Clamp(time, 0, 1.84f));
        }

        public void HideImmediate()
        {
            if (reveal != null) StopCoroutine(reveal);
            reveal = null; State = VictoryRevealState.Hidden; SetModalBlock(false);
            if (overlay) overlay.SetActive(false);
        }

        private IEnumerator Reveal()
        {
            ResetVisuals();
            PrepareCelebration();
            for (float elapsed = 0; elapsed < 1.85f; elapsed += Time.unscaledDeltaTime)
            {
                AnimateFrame(elapsed); yield return null;
            }
            ApplyOpenVisuals(); CompleteReveal();
        }

        private void PrepareCelebration()
        {
            particleStarts = new Vector2[particles.Count];
            particleEnds = new Vector2[particles.Count];
            var rng = new System.Random(271828);
            for (int i = 0; i < particles.Count; i++)
            {
                float x = Mathf.Lerp(-640, 640, (float)rng.NextDouble());
                float y = Mathf.Lerp(-390, 390, (float)rng.NextDouble());
                // Keep the readable center clean and distribute dust in a broad ring around the panel.
                if (Mathf.Abs(x) < 300 && Mathf.Abs(y) < 170)
                    x = (rng.NextDouble() < .5 ? -1 : 1) * Mathf.Lerp(360, 640, (float)rng.NextDouble());
                particleStarts[i] = new Vector2(x, y);
                particleEnds[i] = particleStarts[i] + new Vector2(Mathf.Lerp(-35, 35, (float)rng.NextDouble()), Mathf.Lerp(70, 150, (float)rng.NextDouble()));
                particles[i].anchoredPosition = particleStarts[i]; particles[i].gameObject.SetActive(true);
            }
            foreach (var glint in glints) glint.gameObject.SetActive(true);
        }

        private void AnimateFrame(float t)
        {
            SetAlpha(completionFlash, Pulse(t, 0, .18f) * .45f);
            if (completionFlash) completionFlash.rectTransform.localScale = Vector3.one * Mathf.Lerp(.5f, 1, EaseOut(Mathf.Clamp01(t / .18f)));
            // The celebration stays painterly: no hard scanning beam over the artwork.
            SetAlpha(lightSweep, 0);
            for (int i = 0; i < particles.Count; i++)
            {
                float p = Mathf.Clamp01((t - .12f - (i % 6) * .06f) / 1.2f);
                particles[i].anchoredPosition = Vector2.LerpUnclamped(particleStarts[i], particleEnds[i], EaseOut(p));
                particles[i].localScale = Vector3.one * Mathf.Lerp(.55f, 1.25f, Mathf.Sin(p * Mathf.PI));
                SetAlpha(particles[i].GetComponent<Image>(), Mathf.Sin(p * Mathf.PI) * (i % 6 == 0 ? .62f : .42f));
            }
            for (int i = 0; i < glints.Count; i++)
            {
                float pulse = Pulse(t, .18f + i * .13f, .34f);
                glints[i].alpha = pulse * (i % 2 == 0 ? .8f : .58f);
                glints[i].transform.localScale = Vector3.one * Mathf.Lerp(.65f, 1.08f, pulse);
            }
            float dimT = EaseOut(Mathf.Clamp01((t - .34f) / .25f)); SetAlpha(dimmer, dimmerAlpha * dimT);
            float panelT = EaseOut(Mathf.Clamp01((t - .42f) / .28f));
            panelGroup.alpha = panelT; panel.localScale = Vector3.one * Mathf.Lerp(.98f, 1, panelT);
            if (sealRing) { sealRing.fillAmount = EaseOut(Mathf.Clamp01((t - .58f) / .42f)); SetAlpha(sealRing, Mathf.Clamp01((t - .58f) / .12f)); }
            SetAlpha(sealSpark, 0);
            float buttonsT = EaseOut(Mathf.Clamp01((t - .82f) / .22f));
            buttonGroup.alpha = buttonsT; buttonRoot.anchoredPosition = Vector2.up * Mathf.Lerp(-6, 0, buttonsT);
        }

        private IEnumerator AmbientShimmer()
        {
            while (State == VictoryRevealState.Open)
            {
                yield return new WaitForSecondsRealtime(4.5f);
                for (float t = 0; t < .55f && State == VictoryRevealState.Open; t += Time.unscaledDeltaTime)
                {
                    float p = t / .55f;
                    SetAlpha(sealRing, .10f + Mathf.Sin(p * Mathf.PI) * .08f);
                    yield return null;
                }
                SetAlpha(sealRing, .10f);
            }
        }

        private void ResetVisuals()
        {
            galleryButton.interactable = menuButton.interactable = false;
            panel.localScale = Vector3.one * .98f; panelGroup.alpha = buttonGroup.alpha = 0;
            buttonRoot.anchoredPosition = Vector2.down * 6;
            SetAlpha(dimmer, 0); SetAlpha(completionFlash, 0); SetAlpha(lightSweep, 0);
            SetAlpha(sealRing, 0); SetAlpha(sealSpark, 0); SetAlpha(frameShimmer, 0);
            if (sealRing) sealRing.fillAmount = 0;
        }

        private void ApplyOpenVisuals()
        {
            SetAlpha(dimmer, dimmerAlpha); SetAlpha(completionFlash, 0); SetAlpha(lightSweep, 0);
            SetAlpha(sealRing, 1); SetAlpha(sealSpark, 0); SetAlpha(frameShimmer, 0);
            if (sealRing) sealRing.fillAmount = 1;
            panelGroup.alpha = buttonGroup.alpha = 1; panel.localScale = Vector3.one; buttonRoot.anchoredPosition = Vector2.zero;
            foreach (var particle in particles) particle.gameObject.SetActive(false);
            foreach (var glint in glints) glint.gameObject.SetActive(false);
        }

        private void CompleteReveal()
        {
            reveal = null; State = VictoryRevealState.Open;
            galleryButton.interactable = menuButton.interactable = true;
            collapseButton.gameObject.SetActive(true);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(galleryButton.gameObject);
            RevealCompleted?.Invoke();
        }

        private void BuildParticles()
        {
            if (!celebrationLayer || particles.Count > 0) return;
            for (int i = 0; i < particleCount; i++)
            {
                var go = new GameObject($"GoldDust_{i:00}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rect = (RectTransform)go.transform; rect.SetParent(celebrationLayer, false);
                float size = i % 9 == 0 ? 13 : 5 + i % 7; rect.sizeDelta = new Vector2(size, size);
                rect.localRotation = Quaternion.identity;
                var image = go.GetComponent<Image>();
                image.sprite = completionFlash ? completionFlash.sprite : null;
                image.color = i % 10 == 0 ? new Color32(184, 97, 30, 0) : i % 5 == 0 ? new Color32(255, 216, 139, 0) : new Color32(229, 143, 45, 0);
                image.raycastTarget = false;
                go.SetActive(false); particles.Add(rect);
            }
            if (glintLayer)
                foreach (CanvasGroup glint in glintLayer.GetComponentsInChildren<CanvasGroup>(true))
                    glints.Add(glint);
        }

        private void EnsureRuntimeObjects()
        {
            if (!overlay) overlay = gameObject;
            EnsureButtonGroup();
            BuildParticles();
            if (!collapseButton)
            {
                collapseButton = CreateViewButton("CollapseVictory", panel, Vector2.one,
                    new Vector2(-24, -24), Collapse);
                restoreButton = CreateViewButton("RestoreVictory", overlay.transform, Vector2.right,
                    new Vector2(-24, 24), Restore);
            }

            bool russian = LocalizationSettings.SelectedLocale?.Identifier.Code.StartsWith("ru", StringComparison.OrdinalIgnoreCase) == true;
            collapseButton.GetComponentInChildren<TMP_Text>().text = russian ? "Свернуть" : "Minimize";
            restoreButton.GetComponentInChildren<TMP_Text>().text = russian ? "К итогам" : "Back to results";
            panel.gameObject.SetActive(true);
            collapseButton.gameObject.SetActive(false);
            restoreButton.gameObject.SetActive(false);
        }

        private Button CreateViewButton(string name, Transform parent, Vector2 anchor, Vector2 offset, Action clicked)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)root.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = new Vector2(188, 46);

            var image = root.GetComponent<Image>();
            image.color = new Color32(83, 54, 35, 255);
            var button = root.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => clicked());

            var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(rect, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.font = menuButton.GetComponentInChildren<TMP_Text>(true).font;
            label.fontSize = 23;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color32(247, 225, 187, 255);
            label.raycastTarget = false;
            return button;
        }

        private void Collapse()
        {
            if (!IsRevealComplete) return;
            panel.gameObject.SetActive(false);
            SetAlpha(dimmer, 0);
            restoreButton.gameObject.SetActive(true);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(restoreButton.gameObject);
        }

        private void Restore()
        {
            if (!IsRevealComplete) return;
            restoreButton.gameObject.SetActive(false);
            panel.gameObject.SetActive(true);
            SetAlpha(dimmer, dimmerAlpha);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(collapseButton.gameObject);
        }

        private void EnsureButtonGroup()
        {
            if (buttonGroup || !buttonRoot) return;
            var existing = buttonRoot.GetComponent<CanvasGroup>();
            buttonGroup = existing ? existing : buttonRoot.gameObject.AddComponent<CanvasGroup>();
        }

        private void SetModalBlock(bool blocked)
        {
            if (blocked && preview) preview.SetPreview(false);
            if (paintInput) paintInput.SetModalBlocked(blocked);
            if (input) input.IsSuspended = blocked;
        }

        private void OpenGallery()
        {
            GalleryRequested?.Invoke(); if (!navigateOnClick) return;
            if (GameAudio.Instance) GameAudio.Instance.StopVictoryCelebration();
            GameLaunch.RequestGallery(); SceneManager.LoadScene("MainMenu");
        }

        private void OpenMenu()
        {
            MenuRequested?.Invoke(); if (!navigateOnClick) return;
            if (GameAudio.Instance) GameAudio.Instance.StopVictoryCelebration();
            SceneManager.LoadScene("MainMenu");
        }
        private static float EaseOut(float t) => 1 - Mathf.Pow(1 - t, 3);
        private static float Pulse(float t, float start, float length) => Mathf.Sin(Mathf.Clamp01((t - start) / length) * Mathf.PI);
        private static void SetAlpha(Graphic graphic, float alpha) { if (!graphic) return; var c = graphic.color; c.a = alpha; graphic.color = c; }

        private void OnDisable()
        {
            if (reveal != null) StopCoroutine(reveal); reveal = null;
            if (galleryButton) galleryButton.onClick.RemoveListener(OpenGallery);
            if (menuButton) menuButton.onClick.RemoveListener(OpenMenu);
            SetModalBlock(false); State = VictoryRevealState.Hidden;
        }
    }
}
