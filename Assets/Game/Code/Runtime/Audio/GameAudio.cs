using System.Collections;
using UnityEngine;

namespace RGBPixelCanvas.Audio
{
    // One application-lifetime player. Each entry scene contains the same prefab;
    // duplicates are discarded before playback, so scene changes never restart music.
    public sealed class GameAudio : MonoBehaviour
    {
        public const string MusicVolumeKey = "rgb.audio.music";
        public const string EffectsVolumeKey = "rgb.audio.effects";
        [SerializeField] private AudioClip[] music;
        [SerializeField] private AudioClip uiClick, colorSwitch, victoryReveal, goldDust;
        [SerializeField] private AudioSource musicA, musicB, effects, victoryRevealSource, goldDustSource;
        [SerializeField, Min(.1f)] private float crossfadeSeconds = 3;
        [SerializeField] private bool playMusic = true;
        public static GameAudio Instance { get; private set; }
        public float MusicVolume { get; private set; }
        public float EffectsVolume { get; private set; }

        private sealed class Voice
        {
            public AudioSource Source;
            public int Track;
            public double Start, End, FadeIn, FadeOut;
        }
        private Voice current, next;
        private Coroutine victoryRevealRoutine, goldDustRoutine;
        private readonly System.Random random = new System.Random();
        private bool started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance() => Instance = null;

        private void Awake()
        {
            if (Instance && Instance != this) { gameObject.SetActive(false); Destroy(gameObject); return; }
            if (!musicA || !musicB || !effects || music == null || music.Length == 0)
            { Debug.LogError("GameAudio requires two music sources, an effects source and a playlist.", this); enabled = false; return; }
            foreach (var clip in music)
                if (!clip || clip.samples <= 0) { Debug.LogError("GameAudio playlist contains an invalid clip.", this); enabled = false; return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, .5f));
            EffectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsVolumeKey, .7f));
            effects.volume = EffectsVolume;
            if (victoryRevealSource) victoryRevealSource.volume = EffectsVolume;
            if (goldDustSource) goldDustSource.volume = EffectsVolume;
            current = new Voice { Source = musicA };
            next = new Voice { Source = musicB };
            AudioSettings.OnAudioConfigurationChanged += OnAudioConfigurationChanged;
        }

        private void Start()
        {
            if (Instance != this) return;
            if (!playMusic) return;
            Restart();
        }
        private double Length(int index) => (double)music[index].samples / music[index].frequency;
        private void Restart()
        {
            current.Source.Stop(); next.Source.Stop();
            int index = MusicPlaybackRules.NextTrack(music.Length, -1, random);
            // Give the streaming decoder time to open and buffer the first track.
            Schedule(current, index, AudioSettings.dspTime + 1.0, .5);
            QueueNext();
            started = true;
        }
        private void Schedule(Voice voice, int index, double start, double fadeIn)
        {
            voice.Track = index; voice.Start = start; voice.End = start + Length(index);
            voice.FadeIn = fadeIn; voice.FadeOut = 0;
            voice.Source.clip = music[index]; voice.Source.volume = 0;
            voice.Source.PlayScheduled(start);
            voice.Source.SetScheduledEndTime(voice.End);
        }
        private void QueueNext()
        {
            int index = MusicPlaybackRules.NextTrack(music.Length, current.Track, random);
            double overlap = MusicPlaybackRules.Overlap(Length(current.Track), Length(index), crossfadeSeconds);
            current.FadeOut = overlap;
            Schedule(next, index, current.End - overlap, overlap);
        }
        private void Update()
        {
            if (Instance != this || !started) return;
            double now = AudioSettings.dspTime;
            if (now >= next.End) { Restart(); return; } // Recover after a long suspended update loop.
            if (now >= current.End)
            {
                current.Source.Stop();
                var previous = current; current = next; next = previous;
                QueueNext();
            }
            ApplyMusicVolume(now);
        }
        private void ApplyMusicVolume(double now)
        {
            current.Source.volume = MusicVolume * MusicPlaybackRules.Gain(now, current.Start, current.End, current.FadeIn, current.FadeOut);
            next.Source.volume = MusicVolume * MusicPlaybackRules.Gain(now, next.Start, next.End, next.FadeIn, next.FadeOut);
        }
        public void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MusicVolumeKey, MusicVolume);
            if (started) ApplyMusicVolume(AudioSettings.dspTime);
        }
        public void SetEffectsVolume(float value)
        {
            EffectsVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(EffectsVolumeKey, EffectsVolume);
            effects.volume = EffectsVolume;
            if (victoryRevealSource) victoryRevealSource.volume = EffectsVolume;
            if (goldDustSource) goldDustSource.volume = EffectsVolume;
        }
        public void PlayUiClick() { if (uiClick) effects.PlayOneShot(uiClick); }
        public void PlayColorSwitch() { if (colorSwitch) effects.PlayOneShot(colorSwitch); }
        public void PlayVictoryCelebration()
        {
            if (victoryRevealSource && victoryReveal)
            {
                if (victoryRevealRoutine != null) StopCoroutine(victoryRevealRoutine);
                victoryRevealRoutine = StartCoroutine(PlayTimed(victoryRevealSource, victoryReveal, 0,
                    Mathf.Max(.1f, victoryReveal.length - .05f), 1.4f, .9f));
            }
            if (goldDustSource && goldDust)
            {
                if (goldDustRoutine != null) StopCoroutine(goldDustRoutine);
                goldDustRoutine = StartCoroutine(PlayTimed(goldDustSource, goldDust, .12f, 1.65f, .3f, .72f));
            }
        }

        public void StopVictoryCelebration(float fadeOut = .35f)
        {
            if (victoryRevealRoutine != null) StopCoroutine(victoryRevealRoutine);
            if (goldDustRoutine != null) StopCoroutine(goldDustRoutine);
            victoryRevealRoutine = victoryRevealSource && victoryRevealSource.isPlaying
                ? StartCoroutine(FadeAndStop(victoryRevealSource, fadeOut)) : null;
            goldDustRoutine = goldDustSource && goldDustSource.isPlaying
                ? StartCoroutine(FadeAndStop(goldDustSource, fadeOut)) : null;
        }

        private IEnumerator FadeAndStop(AudioSource source, float duration)
        {
            float startVolume = source.volume;
            for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                source.volume = startVolume * (1 - Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            source.Stop(); source.clip = null;
        }

        private IEnumerator PlayTimed(AudioSource source, AudioClip clip, float delay, float duration, float fadeOut, float gain)
        {
            source.Stop(); source.clip = clip; source.volume = EffectsVolume * gain;
            if (delay > 0) yield return new WaitForSecondsRealtime(delay);
            source.Play();
            float elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float fade = elapsed > duration - fadeOut ? Mathf.Clamp01((duration - elapsed) / fadeOut) : 1;
                source.volume = EffectsVolume * gain * fade;
                yield return null;
            }
            source.Stop(); source.clip = null;
        }
        private void OnAudioConfigurationChanged(bool deviceChanged) { if (started) Restart(); }
        private void OnApplicationPause(bool paused) { if (paused && Instance == this) PlayerPrefs.Save(); }
        private void OnApplicationQuit() { if (Instance == this) PlayerPrefs.Save(); }
        private void OnDestroy()
        {
            if (Instance != this) return;
            AudioSettings.OnAudioConfigurationChanged -= OnAudioConfigurationChanged;
            if (victoryRevealSource) victoryRevealSource.Stop();
            if (goldDustSource) goldDustSource.Stop();
            Instance = null;
        }
    }
}
