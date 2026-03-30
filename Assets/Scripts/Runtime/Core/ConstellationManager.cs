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
using System.Collections.Generic;

namespace VRNavigator.Core
{
    /// <summary>
    /// Implements a persistent gamification mechanic:
    /// As the user reads/listens to events, 'stars' light up on the ceiling.
    /// Connects to GalleryManager's OnEventViewed event.
    /// </summary>
    public class ConstellationManager : MonoBehaviour
    {
        [Tooltip("The base emission level for unvisited stars (0-1)")]
        public float dimEmission = 0.1f;
        [Tooltip("Emission level for visited stars")]
        public float brightEmission = 3.5f;
        
        public static ConstellationManager Instance { get; private set; }
        
        // Dictionary to track generated stars
        private Dictionary<string, Renderer> _stars = new Dictionary<string, Renderer>();
        private static Dictionary<string, Renderer> _pendingStars = new Dictionary<string, Renderer>();
        private AudioClip _chimeClip;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            foreach (var kvp in _pendingStars)
            {
                _stars[kvp.Key] = kvp.Value;
                SetStarEmission(kvp.Value, dimEmission, Color.gray);
            }
            _pendingStars.Clear();

            // Pre-generate the chime sound once for all stars
            _chimeClip = GenerateChimeClip();
        }

        public static void RegisterStar(string eventId, Renderer r)
        {
            if (Instance != null)
            {
                Instance._stars[eventId] = r;
                Instance.SetStarEmission(r, Instance.dimEmission, Color.gray);
            }
            else
            {
                _pendingStars[eventId] = r;
            }
        }

        private void Start()
        {
            // Subscribe to standard gallery events
            if (GalleryManager.Instance != null)
            {
                GalleryManager.Instance.OnEventViewed += HandleEventViewed;
                GalleryManager.Instance.OnGalleryReset += ResetConstellation;
            }
        }

        private void OnDestroy()
        {
            if (GalleryManager.Instance != null)
            {
                GalleryManager.Instance.OnEventViewed -= HandleEventViewed;
                GalleryManager.Instance.OnGalleryReset -= ResetConstellation;
            }
        }

        private void HandleEventViewed(VRNavigator.Data.EventData eventData)
        {
            if (_stars.TryGetValue(eventData.eventId, out Renderer starRen))
            {
                // Light up the star
                SetStarEmission(starRen, brightEmission, new Color(1f, 0.9f, 0.4f)); // Golden glow
                
                // Play chime at the star's position using the shared cached clip
                if (_chimeClip != null)
                    AudioSource.PlayClipAtPoint(_chimeClip, starRen.transform.position, 0.8f);
            }
        }

        private void ResetConstellation()
        {
            foreach (var star in _stars.Values)
            {
                SetStarEmission(star, dimEmission, Color.gray);
            }
        }

        private void SetStarEmission(Renderer r, float intensity, Color color)
        {
            if (r.material != null)
            {
                r.material.EnableKeyword("_EMISSION");
                r.material.SetColor("_EmissionColor", color * intensity);
            }
        }

        private void PlaySuccessChime(AudioSource src)
        {
            if (_chimeClip != null)
                src.PlayOneShot(_chimeClip);
        }

        /// <summary>
        /// Generate the chime AudioClip once. Reused across all star activations.
        /// </summary>
        private AudioClip GenerateChimeClip()
        {
            int sampleRate = 44100;
            float duration = 0.5f;
            float[] samples = new float[(int)(sampleRate * duration)];
            
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                float envelope = Mathf.Exp(-t * 5f);
                float wave = Mathf.Sin(t * 1200f * Mathf.PI * 2f); 
                samples[i] = wave * envelope * 0.3f;
            }

            AudioClip clip = AudioClip.Create("StarChime", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
