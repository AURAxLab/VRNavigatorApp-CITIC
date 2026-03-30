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
using VRNavigator.Data;

namespace VRNavigator.Audio
{
    /// <summary>
    /// Handles event-specific narration audio playback.
    /// Supports spatial audio (narration comes from the frame),
    /// subtitle display, and auto-play on gaze/select.
    /// </summary>
    public class NarrationController : MonoBehaviour
    {
        [Header("Audio")]
        [SerializeField] private AudioSource narrationSource;
        [SerializeField] [Range(0f, 1f)] private float narrationVolume = 0.8f;

        [Header("Spatial Audio")]
        [SerializeField] private float spatialBlend = 1f; // 1 = fully 3D
        [SerializeField] private float minDistance = 0.5f;
        [SerializeField] private float maxDistance = 6f;
        [SerializeField] private AudioRolloffMode rolloff = AudioRolloffMode.Logarithmic;

        [Header("Subtitles")]
        [SerializeField] private TMPro.TextMeshProUGUI subtitleText;
        [SerializeField] private CanvasGroup subtitlePanel;
        [SerializeField] private float subtitleFadeDuration = 0.3f;

        [Header("Behavior")]
        [SerializeField] private bool autoPlayOnSelect = true;
        [SerializeField] private float autoStopDistance = 8f;
        [SerializeField] private Transform playerCamera;

        private EventData _currentEvent;
        private AudioClip _loadedClip;
        private bool _isPlaying;
        private Coroutine _distanceCheckCoroutine;

        private void Start()
        {
            if (narrationSource == null)
            {
                narrationSource = gameObject.AddComponent<AudioSource>();
            }

            ConfigureAudioSource();
            HideSubtitles();
        }

        private void ConfigureAudioSource()
        {
            narrationSource.spatialBlend = spatialBlend;
            narrationSource.minDistance = minDistance;
            narrationSource.maxDistance = maxDistance;
            narrationSource.rolloffMode = rolloff;
            narrationSource.volume = narrationVolume;
            narrationSource.playOnAwake = false;
            narrationSource.loop = false;
        }

        /// <summary>
        /// Load narration for a specific event from StreamingAssets.
        /// Call this from EventDisplay.Initialize().
        /// </summary>
        public IEnumerator LoadNarration(EventData eventData)
        {
            if (string.IsNullOrEmpty(eventData.narrationAudioPath))
            {
                Debug.Log($"[Narration] No narration path for event: {eventData.eventId}");
                yield break;
            }

            _currentEvent = eventData;

            string fullPath = Path.Combine(
                Application.streamingAssetsPath,
                "EventContent",
                eventData.narrationAudioPath
            );

            string uri = fullPath.Contains("://") ? fullPath : "file:///" + fullPath;

            // Determine audio type from extension
            AudioType audioType = AudioType.OGGVORBIS;
            string ext = Path.GetExtension(eventData.narrationAudioPath).ToLower();
            if (ext == ".wav") audioType = AudioType.WAV;
            else if (ext == ".mp3") audioType = AudioType.MPEG;

            using var request = UnityWebRequestMultimedia.GetAudioClip(uri, audioType);
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                _loadedClip = DownloadHandlerAudioClip.GetContent(request);
                narrationSource.clip = _loadedClip;
                Debug.Log($"[Narration] Loaded narration for: {eventData.title} ({_loadedClip.length:F1}s)");
            }
            else
            {
                Debug.LogWarning($"[Narration] Failed to load narration: {fullPath} — {request.error}");
            }
        }

        /// <summary>
        /// Play the narration. If already playing, restart.
        /// </summary>
        public void Play()
        {
            if (_loadedClip == null || narrationSource == null) return;

            narrationSource.clip = _loadedClip;
            narrationSource.Play();
            _isPlaying = true;

            // Show subtitle with description text
            if (_currentEvent != null)
            {
                ShowSubtitles(_currentEvent.description);
            }

            // Start distance check to auto-stop when player walks away
            if (_distanceCheckCoroutine != null)
                StopCoroutine(_distanceCheckCoroutine);
            _distanceCheckCoroutine = StartCoroutine(DistanceCheck());

            Debug.Log($"[Narration] Playing: {_currentEvent?.title}");
        }

        /// <summary>
        /// Stop narration playback.
        /// </summary>
        public void Stop()
        {
            if (narrationSource != null && narrationSource.isPlaying)
            {
                StartCoroutine(FadeOutAndStop());
            }
            else
            {
                _isPlaying = false;
                HideSubtitles();
            }
        }

        /// <summary>
        /// Toggle play/pause.
        /// </summary>
        public void TogglePlayback()
        {
            if (_isPlaying)
                Stop();
            else
                Play();
        }

        /// <summary>
        /// Check if narration is currently playing.
        /// </summary>
        public bool IsPlaying => _isPlaying && narrationSource != null && narrationSource.isPlaying;

        /// <summary>
        /// Check if narration audio has been loaded.
        /// </summary>
        public bool HasNarration => _loadedClip != null;

        /// <summary>
        /// Set narration volume at runtime.
        /// </summary>
        public void SetVolume(float volume)
        {
            narrationVolume = Mathf.Clamp01(volume);
            if (narrationSource != null)
                narrationSource.volume = narrationVolume;
        }

        /// <summary>
        /// Fade out audio smoothly then stop.
        /// </summary>
        private IEnumerator FadeOutAndStop()
        {
            float startVolume = narrationSource.volume;
            float elapsed = 0f;
            float duration = 0.5f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                narrationSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / duration);
                yield return null;
            }

            narrationSource.Stop();
            narrationSource.volume = narrationVolume; // Restore for next play
            _isPlaying = false;
            HideSubtitles();
        }

        /// <summary>
        /// Auto-stop narration if the player walks too far from the frame.
        /// </summary>
        private IEnumerator DistanceCheck()
        {
            if (playerCamera == null)
            {
                // Try to find the main camera
                playerCamera = Camera.main?.transform;
            }

            while (_isPlaying && narrationSource.isPlaying)
            {
                if (playerCamera != null)
                {
                    float distance = Vector3.Distance(transform.position, playerCamera.position);
                    if (distance > autoStopDistance)
                    {
                        Debug.Log($"[Narration] Auto-stopping, player moved {distance:F1}m away");
                        Stop();
                        yield break;
                    }
                }

                yield return new WaitForSeconds(0.5f); // Check every half second
            }

            // Narration finished naturally
            _isPlaying = false;
            HideSubtitles();
        }

        private void ShowSubtitles(string text)
        {
            if (subtitleText != null)
                subtitleText.text = text;

            if (subtitlePanel != null)
                StartCoroutine(FadeCanvasGroup(subtitlePanel, 0f, 1f, subtitleFadeDuration));
        }

        private void HideSubtitles()
        {
            if (subtitlePanel != null)
                StartCoroutine(FadeCanvasGroup(subtitlePanel, subtitlePanel.alpha, 0f, subtitleFadeDuration));
        }

        private IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                group.alpha = Mathf.Lerp(from, to, elapsed / duration);
                yield return null;
            }
            group.alpha = to;
        }

        private void OnDestroy()
        {
            if (_loadedClip != null)
                Destroy(_loadedClip);
        }
    }
}
