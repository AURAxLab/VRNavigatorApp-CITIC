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
using TMPro;

namespace VRNavigator.Core
{
    /// <summary>
    /// Mini-game module that prompts users to find a specific gallery item.
    /// Can be spawned near the Lobby Agent.
    /// </summary>
    public class DetectiveMission : MonoBehaviour
    {
        [Tooltip("The Event ID the user needs to find")]
        public string targetEventId = "acreditacion_sinaes_2013";
        
        [Tooltip("The actual TextMeshPro to show the mission text")]
        public TextMeshProUGUI missionText;

        private bool _missionCompleted = false;
        private Vector3 _startPos;
        private AudioSource _audio;
        private AudioClip _fanfareClip;
        private AudioClip _pingClip;

        private void Start()
        {
            if (missionText != null)
            {
                missionText.text = "🕵️‍♂️ Misión de Explorador:\nBusca el año en que SINAES acreditó por primera vez al Bachillerato.";
            }

            if (GalleryManager.Instance != null)
            {
                GalleryManager.Instance.OnEventViewed += OnEventViewed;
                GalleryManager.Instance.OnGalleryReset += ResetMission;
            }

            // Setup interaction
            _startPos = transform.position;
            _audio = gameObject.AddComponent<AudioSource>();
            var btn = gameObject.GetComponent<VRNavigator.UI.SimpleInvokeButton>();
            if (btn == null) btn = gameObject.AddComponent<VRNavigator.UI.SimpleInvokeButton>();
            btn.target = this;
            btn.methodName = "OnInteracted";

            // Pre-cache procedural audio clips to avoid runtime GC pressure on Quest 3
            _fanfareClip = GenerateFanfare();
            _pingClip = GeneratePing();

            // Visual feedback: emit light if possible
            var light = gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Color.cyan;
            light.range = 2f;
            light.intensity = 1f;
        }

        private void OnDestroy()
        {
            if (GalleryManager.Instance != null)
            {
                GalleryManager.Instance.OnEventViewed -= OnEventViewed;
                GalleryManager.Instance.OnGalleryReset -= ResetMission;
            }
        }

        private void OnEventViewed(VRNavigator.Data.EventData eventData)
        {
            if (!_missionCompleted && eventData.eventId == targetEventId)
            {
                _missionCompleted = true;
                if (missionText != null)
                {
                    missionText.text = "✅ ¡MISION CUMPLIDA!\nEncontraste la Acreditación SINAES 2013.";
                    missionText.color = new Color(0.2f, 1f, 0.2f);
                }

                // Play cached fanfare
                if (_audio != null && _fanfareClip != null)
                    _audio.PlayOneShot(_fanfareClip);
            }
        }

        private void ResetMission()
        {
            _missionCompleted = false;
            if (missionText != null)
            {
                missionText.text = "🕵️‍♂️ Misión de Explorador:\nBusca el año en que SINAES acreditó por primera vez al Bachillerato.";
                missionText.color = Color.white;
            }
        }

        private void Update()
        {
            if (!_missionCompleted)
            {
                transform.Rotate(Vector3.up * 45f * Time.deltaTime);
                transform.position = _startPos + new Vector3(0, Mathf.Sin(Time.time * 3f) * 0.15f, 0);
            }
        }

        public void OnInteracted()
        {
            if (!_missionCompleted && _audio != null)
            {
                // Play cached ping
                if (_pingClip != null)
                    _audio.PlayOneShot(_pingClip);

                if (missionText != null) 
                {
                    missionText.color = Color.cyan;
                    Invoke(nameof(ResetTextColor), 1.0f);
                }
            }
        }

        private AudioClip GenerateFanfare()
        {
            int sampleRate = 44100;
            float duration = 1.0f;
            float[] samples = new float[(int)(sampleRate * duration)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                float freq = t < 0.3f ? 440f : (t < 0.6f ? 554.37f : 659.25f);
                float envelope = 1.0f - (t % 0.3f) / 0.3f;
                samples[i] = Mathf.Sin(t * freq * Mathf.PI * 2f) * envelope * 0.4f;
            }
            AudioClip clip = AudioClip.Create("Fanfare", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip GeneratePing()
        {
            int sampleRate = 44100;
            float duration = 0.5f;
            float[] samples = new float[(int)(sampleRate * duration)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                samples[i] = Mathf.Sin(t * 880f * Mathf.PI * 2f) * Mathf.Exp(-t * 5f) * 0.3f;
            }
            AudioClip clip = AudioClip.Create("Ping", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void ResetTextColor()
        {
            if (!_missionCompleted && missionText != null) missionText.color = Color.white;
        }
    }
}
