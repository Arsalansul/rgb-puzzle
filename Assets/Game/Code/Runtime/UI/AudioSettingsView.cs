using RGBPixelCanvas.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RGBPixelCanvas.UI
{
    public sealed class AudioSettingsView : MonoBehaviour
    {
        [SerializeField] private Slider musicSlider, effectsSlider;
        [SerializeField] private TMP_Text musicValue, effectsValue;
        private void OnEnable()
        {
            var audio = GameAudio.Instance;
            musicSlider.SetValueWithoutNotify(audio ? audio.MusicVolume : PlayerPrefs.GetFloat(GameAudio.MusicVolumeKey, .5f));
            effectsSlider.SetValueWithoutNotify(audio ? audio.EffectsVolume : PlayerPrefs.GetFloat(GameAudio.EffectsVolumeKey, .7f));
            RefreshLabels();
            musicSlider.onValueChanged.AddListener(ChangeMusic);
            effectsSlider.onValueChanged.AddListener(ChangeEffects);
        }
        private void ChangeMusic(float value) { if (GameAudio.Instance) GameAudio.Instance.SetMusicVolume(value); RefreshLabels(); }
        private void ChangeEffects(float value) { if (GameAudio.Instance) GameAudio.Instance.SetEffectsVolume(value); RefreshLabels(); }
        private void RefreshLabels()
        {
            musicValue.text = Mathf.RoundToInt(musicSlider.value * 100) + "%";
            effectsValue.text = Mathf.RoundToInt(effectsSlider.value * 100) + "%";
        }
        private void OnDisable()
        {
            musicSlider.onValueChanged.RemoveListener(ChangeMusic);
            effectsSlider.onValueChanged.RemoveListener(ChangeEffects);
            GamePreferences.Save();
        }
    }
}
