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
using UnityEngine.Events;

namespace VRNavigator.UI
{
    /// <summary>
    /// A simple interactable that invokes a method on a target component when clicked or triggered.
    /// Can be activated by VR controllers or mouse click.
    /// </summary>
    public class SimpleInvokeButton : MonoBehaviour
    {
        public MonoBehaviour target;
        public string methodName;

        private AudioSource _audioSource;

        private void Start()
        {
            _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.spatialBlend = 1.0f; 
            _audioSource.volume = 0.5f;
            _audioSource.minDistance = 1f;
            _audioSource.maxDistance = 5f;
        }

        private void OnMouseDown()
        {
            InvokeAction();
        }

        public void InvokeAction()
        {
            PlayBloop();

            if (target != null && !string.IsNullOrEmpty(methodName))
            {
                target.SendMessage(methodName, SendMessageOptions.DontRequireReceiver);
            }
        }

        private void PlayBloop()
        {
            if (_audioSource == null) return;

            int sampleRate = 44100;
            float duration = 0.1f;
            float[] samples = new float[(int)(sampleRate * duration)];
            
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                float envelope = Mathf.Exp(-t * 30f);
                float wave = Mathf.Sin(t * 800f * Mathf.PI * 2f); // High pitch bloop
                samples[i] = wave * envelope * 0.5f;
            }

            AudioClip clip = AudioClip.Create("UI_Bloop", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);

            _audioSource.PlayOneShot(clip);
            Destroy(clip, duration + 0.1f);
        }
    }
}
