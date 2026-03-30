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
using UnityEngine.UI;
using TMPro;

namespace VRNavigator.UI
{
    /// <summary>
    /// Displays a microphone icon that pulses when the user speaks.
    /// This serves as a HUD feedback so the user knows the Agent/VR is listening.
    /// Used for OVARP integration.
    /// </summary>
    public class VoiceInputHUD : MonoBehaviour
    {
        public Image micIcon;
        public TextMeshProUGUI statusText;
        public Color idleColor = new Color(0.3f, 0.3f, 0.3f, 0.8f);
        public Color activeColor = new Color(0.2f, 0.7f, 1f, 1f);
        public float sensitivity = 100f; // Multiplier for mic volume

        private AudioClip _micClip;
        private string _activeMic;
        private float[] _samples = new float[128];
        private float _currentVolume = 0f;

        private void Start()
        {
            if (micIcon != null) micIcon.color = idleColor;
            if (statusText != null) statusText.text = "Micrófono Apagado";

            // Initialize Microphone if available
            if (Microphone.devices.Length > 0)
            {
                _activeMic = Microphone.devices[0];
                try {
                    _micClip = Microphone.Start(_activeMic, true, 10, 44100);
                    if (statusText != null) statusText.text = "Escuchando...";
                    Debug.Log($"[VoiceInputHUD] Using mic: {_activeMic}");
                } catch {
                    Debug.LogWarning("[VoiceInputHUD] Could not start microphone.");
                }
            }
            else
            {
                if (statusText != null) statusText.text = "Sin Micrófono";
            }
        }

        private void Update()
        {
            if (_micClip == null) return;

            // Get current microphone volume
            int pos = Microphone.GetPosition(_activeMic);
            if (pos > 128)
            {
                _micClip.GetData(_samples, pos - 128);
                float sum = 0;
                for (int i = 0; i < 128; i++)
                {
                    sum += _samples[i] * _samples[i];
                }
                float rms = Mathf.Sqrt(sum / 128f);
                float volume = rms * sensitivity;
                
                // Smooth volume
                _currentVolume = Mathf.Lerp(_currentVolume, volume, Time.deltaTime * 10f);

                // Animate UI
                if (micIcon != null)
                {
                    // Scale pulses between 1.0 and 1.5 based on volume
                    float scale = 1f + Mathf.Clamp(_currentVolume, 0f, 0.5f);
                    micIcon.transform.localScale = new Vector3(scale, scale, 1f);

                    // Color shifts to active color when speaking loud enough
                    if (_currentVolume > 0.1f)
                        micIcon.color = Color.Lerp(micIcon.color, activeColor, Time.deltaTime * 15f);
                    else
                        micIcon.color = Color.Lerp(micIcon.color, idleColor, Time.deltaTime * 5f);
                }
            }
        }

        private void OnDestroy()
        {
            if (_activeMic != null && Microphone.IsRecording(_activeMic))
            {
                Microphone.End(_activeMic);
            }
        }
    }
}
