using UnityEngine;
using YG;

namespace TankGame.Core
{
    /// <summary>
    /// Фоновая музыка. Яндекс требования:
    /// 1.19.2 звук должен останавливаться при сворачивании вкладки (OnApplicationFocus + AudioListener.pause).
    /// 1.19.3 при показе полноэкранной рекламы игра+звук на паузе (YG2.isPauseGame).
    /// Музыка — AudioSource loop, не влияет на билд размер критично (~10МБ).
    /// </summary>
    public class MusicManager : MonoBehaviour
    {
        public static MusicManager Instance { get; private set; }

        AudioSource src;
        float baseVolume = 0.1f;
        bool wasPlayingBeforeAd;

        const string PrefsKey = "musicVolume";

        void Awake()
        {
            Instance = this;
            var go = new GameObject("Music");
            go.transform.SetParent(transform);
            src = go.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            src.ignoreListenerPause = false; // чтобы AudioListener.pause глушил

            // Загрузка клипа из Resources/Audio (после импорта wav)
            var clip = Resources.Load<AudioClip>("Audio/NeonRoadTrip");
            if (clip == null)
                clip = Resources.Load<AudioClip>("Audio/NeonRoadTrip_1");
            if (clip != null) src.clip = clip;
            else Debug.LogWarning("[MusicManager] AudioClip не найден в Resources/Audio. Проверь что NeonRoadTrip.wav импортирован.");

            // Загрузить громкость: облако -> PlayerPrefs -> дефолт 10% (требование не громкой музыки)
            float v = 0.1f;
            if (YG2.saves != null) v = YG2.saves.musicVolume;
            // если в сохранениях дефолтный 0.6 от старой версии и PlayerPrefs пуст — считаем что это первый запуск, ставим 0.1
            if (!PlayerPrefs.HasKey(PrefsKey) && Mathf.Approximately(v, 0.6f)) v = 0.1f;
            if (PlayerPrefs.HasKey(PrefsKey)) v = PlayerPrefs.GetFloat(PrefsKey, v);
            baseVolume = Mathf.Clamp01(v);
            ApplyVolume();

            // Подписываемся на паузу от рекламы (YG2)
            // YG2.isPauseGame и событие onCloseAnyAdv можно использовать, но достаточно Update polling
        }

        void Start()
        {
            // Автозапуск только после взаимодействия? Яндекс не запрещает музыку, но браузеры требуют user gesture.
            // Пытаемся запустить тихо, если не получится — запустится при первом нажатии В БОЙ / любом клике
            TryPlay();
        }

        void Update()
        {
            // Яндекс требование: музыка на паузе когда реклама открыта
            if (YG2.isPauseGame)
            {
                if (src.isPlaying)
                {
                    wasPlayingBeforeAd = true;
                    src.Pause();
                }
                return;
            }
            if (wasPlayingBeforeAd && !src.isPlaying && !IsMutedByFocus())
            {
                wasPlayingBeforeAd = false;
                if (src.clip == null) TryLoadClip();
                if (src.clip != null) src.UnPause();
                ApplyVolume();
                return;
            }

            // Если вкладка в фоне — AudioListener.pause уже глушит, дополнительно паузим
            if (IsMutedByFocus() && src.isPlaying) src.Pause();
            else if (!IsMutedByFocus() && !src.isPlaying && !YG2.isPauseGame && baseVolume > 0.001f)
            {
                if (src.clip == null) TryLoadClip();
                if (src.clip != null) TryPlay();
            }

            ApplyVolume();
        }

        void TryLoadClip()
        {
            if (src.clip != null) return;
            var clip = Resources.Load<AudioClip>("Audio/NeonRoadTrip");
            if (clip == null) clip = Resources.Load<AudioClip>("Audio/NeonRoadTrip_1");
            if (clip == null) clip = Resources.Load<AudioClip>("Audio/1. Neon Road Trip");
            if (clip != null) src.clip = clip;
        }

        bool IsMutedByFocus() => AudioListener.pause;

        void ApplyVolume()
        {
            if (src == null) return;
            src.volume = IsMutedByFocus() || YG2.isPauseGame ? 0f : baseVolume;
            // Не трогаем src.mute, чтобы не конфликтовать с плагином
        }

        public float Volume => baseVolume;

        public void SetVolume(float v)
        {
            baseVolume = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat(PrefsKey, baseVolume);
            if (YG2.saves != null)
            {
                YG2.saves.musicVolume = baseVolume;
                YG2.SaveProgress();
            }
            ApplyVolume();
            if (baseVolume > 0.001f) TryPlay();
            else src.Pause();
        }

        public void TryPlay()
        {
            if (src == null || src.clip == null) return;
            if (YG2.isPauseGame || IsMutedByFocus()) return;
            if (baseVolume < 0.001f) return;
            if (!src.isPlaying)
            {
                src.Play();
                ApplyVolume();
            }
        }

        public void PauseForSystem() => src?.Pause();
        public void ResumeIfNeeded()
        {
            if (baseVolume > 0.001f && !YG2.isPauseGame && !IsMutedByFocus())
                TryPlay();
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) PauseForSystem();
            else ResumeIfNeeded();
        }

        void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) PauseForSystem();
            else ResumeIfNeeded();
        }

        // Вызывается из GameManager после возрождения — ждёт закрытия рекламы YG2 и возобновляет
        public void ResumeAfterRevive()
        {
            StartCoroutine(ResumeAfterReviveRoutine());
        }
        System.Collections.IEnumerator ResumeAfterReviveRoutine()
        {
            float t = 0f;
            while (YG2.isPauseGame && t < 3f) { t += Time.unscaledDeltaTime; yield return null; }
            // снять системную паузу Яндекса (на случай если AudioListener остался в pause)
            AudioListener.pause = false;
            yield return null;
            if (src.clip == null) TryLoadClip();
            baseVolume = Mathf.Clamp01(baseVolume);
            ApplyVolume();
            if (baseVolume > 0.001f && src != null)
            {
                if (wasPlayingBeforeAd) { wasPlayingBeforeAd = false; if (!src.isPlaying) src.UnPause(); if (!src.isPlaying) src.Play(); }
                else if (!src.isPlaying) src.Play();
            }
            wasPlayingBeforeAd = false;
            ApplyVolume();
        }
    }
}
