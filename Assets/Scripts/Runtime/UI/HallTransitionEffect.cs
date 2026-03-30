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
using System.Collections.Generic;
using UnityEngine;
using VRNavigator.Core;
using VRNavigator.Data;

namespace VRNavigator.UI
{
    /// <summary>
    /// Hall transition system with crossfade/fade-to-black animation.
    /// Renders a full-screen overlay that fades in/out during hall changes.
    /// Works with Quest 3's compositor for comfort (black = passthrough can show).
    /// </summary>
    public class HallTransitionEffect : MonoBehaviour
    {
        [Header("Transition Visual")]
        [SerializeField] private CanvasGroup transitionOverlay;
        [SerializeField] private TMPro.TextMeshProUGUI transitionHallName;
        [SerializeField] private TMPro.TextMeshProUGUI transitionEra;
        [SerializeField] private TMPro.TextMeshProUGUI transitionDescription;
        [SerializeField] private UnityEngine.UI.Image accentBar;

        [Header("Particle Effects")]
        [SerializeField] private ParticleSystem transitionParticles;

        [Header("Timing")]
        [SerializeField] private float fadeInDuration = 0.6f;
        [SerializeField] private float holdDuration = 1.5f;
        [SerializeField] private float fadeOutDuration = 0.8f;
        [SerializeField] private AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Audio")]
        [SerializeField] private AudioSource transitionAudioSource;
        [SerializeField] private AudioClip transitionSound;
        [SerializeField] private float transitionVolume = 0.4f;

        private bool _isTransitioning;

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
            // Start fully transparent
            if (transitionOverlay != null)
            {
                transitionOverlay.alpha = 0f;
                transitionOverlay.gameObject.SetActive(false);
            }
        }

        private void OnHallEntered(HallData hall)
        {
            StartCoroutine(PlayTransition(hall));
        }

        /// <summary>
        /// Play the full transition sequence: fade in → show hall info → fade out.
        /// </summary>
        public IEnumerator PlayTransition(HallData hall)
        {
            if (_isTransitioning) yield break;
            _isTransitioning = true;

            // Set hall info text
            if (transitionHallName != null)
                transitionHallName.text = hall.displayName;

            if (transitionEra != null)
                transitionEra.text = hall.eraPeriod;

            if (transitionDescription != null)
                transitionDescription.text = hall.entranceDescription;

            // Set accent color
            if (accentBar != null && ColorUtility.TryParseHtmlString(hall.accentColor, out Color color))
            {
                accentBar.color = color;
            }

            // Activate overlay
            if (transitionOverlay != null)
                transitionOverlay.gameObject.SetActive(true);

            // Play transition sound
            if (transitionAudioSource != null && transitionSound != null)
            {
                transitionAudioSource.PlayOneShot(transitionSound, transitionVolume);
            }

            // Play particles
            if (transitionParticles != null)
                transitionParticles.Play();

            // ── Fade In ──
            yield return StartCoroutine(Fade(0f, 1f, fadeInDuration));

            // ── Hold (show hall name and info) ──
            yield return new WaitForSeconds(holdDuration);

            // ── Fade Out ──
            yield return StartCoroutine(Fade(1f, 0f, fadeOutDuration));

            // Deactivate overlay
            if (transitionOverlay != null)
                transitionOverlay.gameObject.SetActive(false);

            if (transitionParticles != null)
                transitionParticles.Stop();

            _isTransitioning = false;
        }

        /// <summary>
        /// Smooth fade between two alpha values.
        /// </summary>
        private IEnumerator Fade(float from, float to, float duration)
        {
            if (transitionOverlay == null) yield break;

            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = fadeCurve.Evaluate(elapsed / duration);
                transitionOverlay.alpha = Mathf.Lerp(from, to, t);
                yield return null;
            }

            transitionOverlay.alpha = to;
        }

        /// <summary>
        /// Immediate black screen (used for initial load).
        /// </summary>
        public void SetBlack()
        {
            if (transitionOverlay != null)
            {
                transitionOverlay.gameObject.SetActive(true);
                transitionOverlay.alpha = 1f;
            }
        }

        /// <summary>
        /// Immediately clear the overlay.
        /// </summary>
        public void Clear()
        {
            if (transitionOverlay != null)
            {
                transitionOverlay.alpha = 0f;
                transitionOverlay.gameObject.SetActive(false);
            }
        }
    }
}
