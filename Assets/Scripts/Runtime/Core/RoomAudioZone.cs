/*
 * -----------------------------------------------------------------------------
 * Project: VR Navigator - CITIC/ECCI
 * Author: Alexander Barquero Elizondo, Ph.D.
 * Laboratory: AURAxLab
 * Institution: CITIC/ECCI, Universidad de Costa Rica
 * License: MIT
 * -----------------------------------------------------------------------------
 */

using UnityEngine;
using System.Collections;

namespace VRNavigator.Core
{
    /// <summary>
    /// Attach to a trigger collider representing a room/hall.
    /// When the player enters, this smoothly crossfades the global ambient audio track.
    /// Supports synthetic generated tone if no AudioClip is assigned.
    /// </summary>
    public class RoomAudioZone : MonoBehaviour
    {
        [Header("Audio Settings")]
        [Tooltip("The actual MP3/WAV to play. If empty, plays a procedural ambient tone.")]
        public AudioClip ambientTrack;
        public float volume = 0.4f;
        public float fadeDuration = 1.5f;

        [Header("Procedural Settings (If no clip)")]
        [Tooltip("Base frequency for the ambient room hum")]
        public float baseFrequency = 120f;
        public Color editorGizmoColor = new Color(0, 1, 0, 0.2f);

        [Header("Atmosphere Settings")]
        [Tooltip("HEX color to fade the ambient light to when entering this room")]
        public string accentColorHex = "";

        private static RoomAudioZone _activeZone;
        private AudioSource _source;
        private Coroutine _fadeRoutine;
        private Coroutine _colorRoutine;

        private void Start()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.loop = true;
            _source.spatialBlend = 0f; // 2D ambient sound
            _source.volume = 0f;
            _source.playOnAwake = false;

            if (ambientTrack != null)
            {
                _source.clip = ambientTrack;
            }
            else
            {
                // Generate procedural drone if no clip provided (Server hum, AC noise, etc.)
                GenerateProceduralHum();
            }

            EventDisplay.OnMediaStarted += HandleMediaStarted;
            EventDisplay.OnMediaStopped += HandleMediaStopped;
        }

        private void OnDestroy()
        {
            EventDisplay.OnMediaStarted -= HandleMediaStarted;
            EventDisplay.OnMediaStopped -= HandleMediaStopped;
        }

        private void HandleMediaStarted(EventDisplay display)
        {
            if (_activeZone == this && _source != null && _source.isPlaying)
            {
                if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
                _fadeRoutine = StartCoroutine(FadeVolume(_source, volume * 0.2f, 0.5f));
            }
        }

        private void HandleMediaStopped(EventDisplay display)
        {
            if (_activeZone == this && _source != null && _source.isPlaying)
            {
                if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
                _fadeRoutine = StartCoroutine(FadeVolume(_source, volume, 1.0f));
            }
        }

        private void GenerateProceduralHum()
        {
            int sampleRate = 44100;
            float duration = 2.0f; // 2 seconds loop
            float[] samples = new float[(int)(sampleRate * duration)];
            
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)sampleRate;
                // Layer a sine wave and some low-frequency noise
                float sine = Mathf.Sin(2 * Mathf.PI * baseFrequency * time);
                float noise = (Random.value * 2f - 1f) * 0.1f;
                // Soften it
                samples[i] = (sine * 0.4f + noise) * 0.5f;
            }
            
            _source.clip = AudioClip.Create($"Hum_{baseFrequency}", samples.Length, 1, sampleRate, false);
            _source.clip.SetData(samples, 0);
        }

        private void OnTriggerEnter(Collider other)
        {
            // Simple check: Does it have the Camera?
            if (other.GetComponentInChildren<Camera>() != null || other.CompareTag("Player"))
            {
                if (_activeZone != this)
                {
                    if (_activeZone != null && _activeZone != this)
                        _activeZone.FadeOut();
                        
                    _activeZone = this;
                    FadeIn();
                    ApplyAccentColor();
                }
            }
        }

        private void ApplyAccentColor()
        {
            if (!string.IsNullOrEmpty(accentColorHex) && ColorUtility.TryParseHtmlString(accentColorHex, out Color color))
            {
                if (_colorRoutine != null) StopCoroutine(_colorRoutine);
                // Lower intensity of ambient light so it's not blinding
                _colorRoutine = StartCoroutine(FadeAmbientLight(color * 0.5f, fadeDuration));
            }
        }

        private IEnumerator FadeAmbientLight(Color target, float duration)
        {
            Color start = RenderSettings.ambientLight;
            float elaps = 0;
            while (elaps < duration)
            {
                elaps += Time.deltaTime;
                RenderSettings.ambientLight = Color.Lerp(start, target, elaps / duration);
                yield return null;
            }
            RenderSettings.ambientLight = target;
        }

        public void FadeIn()
        {
            if (!_source.isPlaying) _source.Play();
            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(FadeVolume(_source, volume, fadeDuration));
        }

        public void FadeOut()
        {
            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(FadeVolume(_source, 0f, fadeDuration));
        }

        private IEnumerator FadeVolume(AudioSource src, float targetVol, float duration)
        {
            float startVol = src.volume;
            float elaps = 0;
            while (elaps < duration)
            {
                elaps += Time.deltaTime;
                src.volume = Mathf.Lerp(startVol, targetVol, elaps / duration);
                yield return null;
            }
            src.volume = targetVol;
            if (targetVol <= 0.01f) src.Stop();
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = editorGizmoColor;
            var box = GetComponent<BoxCollider>();
            if (box)
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawCube(box.center, box.size);
            }
        }
    }
}
