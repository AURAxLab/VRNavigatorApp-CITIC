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

namespace VRNavigator.Core
{
    /// <summary>
    /// Procedurally synthesizes and plays echoing footstep sounds 
    /// when the player is moving through the gallery.
    /// Eliminates the need for external MP3s while providing immediate VR grounding.
    /// </summary>
    public class PlayerFootsteps : MonoBehaviour
    {
        public float stepInterval = 0.6f;
        public float minSpeedThreshold = 1.0f;
        
        [Tooltip("The audio pitch to simulate different floors: 0.8=marble, 1.2=wood")]
        public float floorEchoPitch = 1.0f;

        private Vector3 _lastPos;
        private float _timeSinceStep;
        private AudioSource _audio;

        private void Start()
        {
            _lastPos = transform.position;
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.spatialBlend = 0f; // 2D (in player's head)
            _audio.volume = 0.15f; 
        }

        private void Update()
        {
            float speed = Vector3.Distance(transform.position, _lastPos) / Time.deltaTime;
            _lastPos = transform.position;

            // Only step if moving horizontally
            if (speed > minSpeedThreshold)
            {
                _timeSinceStep += Time.deltaTime;
                
                // Sprinting makes steps faster
                float currentInterval = stepInterval / Mathf.Clamp(speed / 3f, 1f, 2.5f);

                if (_timeSinceStep >= currentInterval)
                {
                    PlayFootstep();
                    _timeSinceStep = 0f;
                }
            }
            else
            {
                // Reset sync when stopped
                _timeSinceStep = stepInterval;
            }
        }

        private void PlayFootstep()
        {
            // Create a sharp, short "click/thud" procedurally
            int sampleRate = 44100;
            float duration = 0.15f;
            float[] samples = new float[(int)(sampleRate * duration)];
            
            for (int i = 0; i < samples.Length; i++)
            {
                // Exponent decay envelope
                float t = i / (float)sampleRate;
                float envelope = Mathf.Exp(-t * 20f); 
                
                // Mix of low frequency thud and high frequency "shoe scuff"
                float thud = Mathf.Sin(t * 150f * Mathf.PI * 2f);
                float scuff = Random.Range(-1f, 1f) * 0.3f;
                
                samples[i] = (thud + scuff) * envelope;
            }

            AudioClip clip = AudioClip.Create("Footstep", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);

            _audio.pitch = floorEchoPitch * Random.Range(0.95f, 1.05f); // Slight variation
            _audio.PlayOneShot(clip);
            Destroy(clip, duration + 0.1f);
        }
    }
}
