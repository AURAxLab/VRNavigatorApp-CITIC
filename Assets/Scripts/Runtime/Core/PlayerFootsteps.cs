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

        private const int VARIANT_COUNT = 4;

        private Vector3 _lastPos;
        private float _timeSinceStep;
        private AudioSource _audio;
        private AudioClip[] _footstepClips;

        private void Start()
        {
            _lastPos = transform.position;
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.spatialBlend = 0f; // 2D (in player's head)
            _audio.volume = 0.15f;

            // Pre-generate a pool of footstep variants to avoid runtime GC allocations.
            // Each variant uses a different random seed so the scuff noise differs,
            // giving the illusion of variety without creating clips each frame.
            _footstepClips = new AudioClip[VARIANT_COUNT];
            for (int v = 0; v < VARIANT_COUNT; v++)
            {
                _footstepClips[v] = GenerateFootstepVariant(v);
            }
        }

        private AudioClip GenerateFootstepVariant(int seed)
        {
            Random.InitState(seed * 7919); // Prime-seeded for deterministic but varied noise
            int sampleRate = 44100;
            float duration = 0.15f;
            float[] samples = new float[(int)(sampleRate * duration)];

            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                float envelope = Mathf.Exp(-t * 20f);
                float thud = Mathf.Sin(t * 150f * Mathf.PI * 2f);
                float scuff = Random.Range(-1f, 1f) * 0.3f;
                samples[i] = (thud + scuff) * envelope;
            }

            AudioClip clip = AudioClip.Create($"Footstep_{seed}", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void Update()
        {
            float speed = Vector3.Distance(transform.position, _lastPos) / Time.deltaTime;
            _lastPos = transform.position;

            if (speed > minSpeedThreshold)
            {
                _timeSinceStep += Time.deltaTime;
                float currentInterval = stepInterval / Mathf.Clamp(speed / 3f, 1f, 2.5f);

                if (_timeSinceStep >= currentInterval)
                {
                    PlayFootstep();
                    _timeSinceStep = 0f;
                }
            }
            else
            {
                _timeSinceStep = stepInterval;
            }
        }

        private void PlayFootstep()
        {
            if (_footstepClips == null || _footstepClips.Length == 0) return;

            _audio.pitch = floorEchoPitch * Random.Range(0.95f, 1.05f);
            _audio.PlayOneShot(_footstepClips[Random.Range(0, _footstepClips.Length)]);
        }
    }
}
