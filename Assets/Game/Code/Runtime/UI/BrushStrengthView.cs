using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RGBPixelCanvas.UI
{
    public sealed class BrushStrengthView : MonoBehaviour
    {
        public const string PreferenceKey = "painting.rgbImpactsPerSecond";
        [SerializeField] private Slider slider;
        [SerializeField] private TMP_Text valueLabel;
        private bool preferenceChanged;
        public int Value { get; private set; } = 1;
        public event Action<int> Changed;

        public void Initialize(int defaultValue)
        {
            Value = Mathf.Clamp(PlayerPrefs.GetInt(PreferenceKey, defaultValue), 1, 100);
            slider.minValue = 1;
            slider.maxValue = 100;
            slider.wholeNumbers = true;
            slider.SetValueWithoutNotify(Value);
            RefreshLabel();
        }

        private void OnEnable() => slider.onValueChanged.AddListener(Change);
        private void Change(float value)
        {
            int next = Mathf.Clamp(Mathf.RoundToInt(value), 1, 100);
            if (Value == next) return;
            Value = next;
            RefreshLabel();
            PlayerPrefs.SetInt(PreferenceKey, Value);
            preferenceChanged = true;
            Changed?.Invoke(Value);
        }
        private void RefreshLabel() => valueLabel.text = Value.ToString();
        private void SavePreference()
        {
            if (!preferenceChanged) return;
            GamePreferences.Save();
            preferenceChanged = false;
        }
        private void OnDisable() { slider.onValueChanged.RemoveListener(Change); SavePreference(); }
        private void OnApplicationPause(bool paused) { if (paused) SavePreference(); }
        private void OnApplicationQuit() => SavePreference();
    }
}
