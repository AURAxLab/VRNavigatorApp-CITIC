/*
 * -----------------------------------------------------------------------------
 * Project: VR Navigator - CITIC/ECCI
 * Author: Alexander Barquero Elizondo, Ph.D.
 * Laboratory: AURAxLab
 * Institution: CITIC/ECCI, Universidad de Costa Rica
 * License: MIT
 * -----------------------------------------------------------------------------
 */

using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using VRNavigator.Core;
using VRNavigator.Data;

namespace VRNavigator.Audio
{
    /// <summary>
    /// Manages ambient audio for the gallery.
    /// Crossfades between hall-specific ambient tracks.
    /// </summary>
    public class AmbientAudioManager : MonoBehaviour
    {
        [Header("Audio Sources")]
        [SerializeField] private AudioSource ambientSourceA;
        [SerializeField] private AudioSource ambientSourceB;

        [Header("Settings")]
        [SerializeField] private float crossfadeDuration = 2f;
        [SerializeField] [Range(0f, 1f)] private float ambientVolume = 0.3f;
        [SerializeField] private float spatialBlend = 0f; // 0 = 2D (ambient)

        private bool _useSourceA = true;
        private Coroutine _crossfadeCoroutine;

        private void OnEnable()
        {
            if (GalleryManager.Instance != null)
            {
                GalleryManager.Instance.OnHallEntered += OnHallEntered;
            }
        }

        private void OnDisable()
        {
            if (GalleryManager.Instance != null)
            {
                GalleryManager.Instance.OnHallEntered -= OnHallEntered;
            }
        }

        private void Start()
        {
            SetupSources();
        }

        private void SetupSources()
        {
            ConfigureSource(ambientSourceA);
            ConfigureSource(ambientSourceB);
        }

        private void ConfigureSource(AudioSource source)
        {
            if (source == null) return;
            source.loop = true;
            source.spatialBlend = spatialBlend;
            source.volume = 0f;
            source.playOnAwake = false;
        }

        private void OnHallEntered(HallData hall)
        {
            if (!string.IsNullOrEmpty(hall.ambientAudioPath))
            {
                StartCoroutine(LoadAndPlayAmbient(hall.ambientAudioPath));
            }
            else
            {
                // Fade out current ambient if the new hall has no audio
                if (_crossfadeCoroutine != null)
                    StopCoroutine(_crossfadeCoroutine);
                _crossfadeCoroutine = StartCoroutine(FadeOut(GetActiveSource()));
            }
        }

        private IEnumerator LoadAndPlayAmbient(string relativePath)
        {
            string fullPath = Path.Combine(Application.streamingAssetsPath, "EventContent", relativePath);
            string uri = fullPath.Contains("://") ? fullPath : "file:///" + fullPath;

            using var request = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.OGGVORBIS);
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                var clip = DownloadHandlerAudioClip.GetContent(request);
                PlayWithCrossfade(clip);
            }
            else
            {
                Debug.LogWarning($"[AmbientAudio] Failed to load: {fullPath}");
            }
        }

        /// <summary>
        /// Play a new ambient clip with a crossfade from the current one.
        /// </summary>
        public void PlayWithCrossfade(AudioClip newClip)
        {
            if (_crossfadeCoroutine != null)
                StopCoroutine(_crossfadeCoroutine);

            var incoming = GetInactiveSource();
            var outgoing = GetActiveSource();

            incoming.clip = newClip;
            incoming.Play();

            _crossfadeCoroutine = StartCoroutine(Crossfade(outgoing, incoming));
            _useSourceA = !_useSourceA;
        }

        private IEnumerator Crossfade(AudioSource outgoing, AudioSource incoming)
        {
            float elapsed = 0f;

            while (elapsed < crossfadeDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / crossfadeDuration;

                if (outgoing != null) outgoing.volume = Mathf.Lerp(ambientVolume, 0f, t);
                if (incoming != null) incoming.volume = Mathf.Lerp(0f, ambientVolume, t);

                yield return null;
            }

            if (outgoing != null)
            {
                outgoing.Stop();
                outgoing.volume = 0f;
            }
            if (incoming != null)
            {
                incoming.volume = ambientVolume;
            }
        }

        private IEnumerator FadeOut(AudioSource source)
        {
            if (source == null || !source.isPlaying) yield break;

            float startVolume = source.volume;
            float elapsed = 0f;

            while (elapsed < crossfadeDuration)
            {
                elapsed += Time.deltaTime;
                source.volume = Mathf.Lerp(startVolume, 0f, elapsed / crossfadeDuration);
                yield return null;
            }

            source.Stop();
            source.volume = 0f;
        }

        /// <summary>
        /// Set ambient volume (called from settings panel).
        /// </summary>
        public void SetAmbientVolume(float volume)
        {
            ambientVolume = Mathf.Clamp01(volume);
            var active = GetActiveSource();
            if (active != null && active.isPlaying)
                active.volume = ambientVolume;
        }

        private AudioSource GetActiveSource() => _useSourceA ? ambientSourceA : ambientSourceB;
        private AudioSource GetInactiveSource() => _useSourceA ? ambientSourceB : ambientSourceA;
    }
}
