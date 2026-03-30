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
    /// A small interactive physical prop. 
    /// Plays an archaic "floppy drive" noise when touched or clicked.
    /// Can be pushed because of its Rigidbody physics.
    /// </summary>
    public class InteractiveServer : MonoBehaviour
    {
        private AudioSource _audio;
        private AudioClip _punchCardClip;

        private void Start()
        {
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.spatialBlend = 1f;

            gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

            // Make it physically interactable
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = 20f; // Heavy old server
            rb.linearDamping = 5f;
            rb.angularDamping = 5f;
            rb.isKinematic = true;

            // VR Interaction Hook setup
            gameObject.AddComponent<UI.SimpleInvokeButton>().target = this;
            gameObject.GetComponent<UI.SimpleInvokeButton>().methodName = "OnTouchServer";

            // Cache the procedural audio to prevent GC spikes on Quest 3
            GenerateProceduralAudio();
        }

        private void GenerateProceduralAudio()
        {
            int sampleRate = 44100;
            float duration = 0.8f;
            float[] samples = new float[(int)(sampleRate * duration)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                float noise = (Random.value * 2f - 1f) * 0.4f;
                float modulation = Mathf.Sign(Mathf.Sin(t * 80f * Mathf.PI * 2f));
                samples[i] = noise * modulation * Mathf.Exp(-t * 2f);
            }

            _punchCardClip = AudioClip.Create("Floppy_Read", samples.Length, 1, sampleRate, false);
            _punchCardClip.SetData(samples, 0);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.relativeVelocity.magnitude > 0.5f)
            {
                OnTouchServer();
            }
        }

        public void OnTouchServer()
        {
            var rb = GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = false;

            if (_audio.isPlaying || _punchCardClip == null) return;

            _audio.PlayOneShot(_punchCardClip);
        }
    }
}
