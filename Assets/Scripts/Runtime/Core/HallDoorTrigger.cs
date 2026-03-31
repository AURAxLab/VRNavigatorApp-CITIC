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
using UnityEngine;

namespace VRNavigator.Core
{
    /// <summary>
    /// Trigger zone placed at hall doors/portals.
    /// When the player enters the zone, initiates a hall transition.
    /// Attach to the HallDoor prefab's trigger collider.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class HallDoorTrigger : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private string targetHallId;
        [SerializeField] private TMPro.TextMeshProUGUI doorLabel;
        [SerializeField] private GameObject portalEffect;

        [Header("Settings")]
        [SerializeField] private float activationDelay = 0.5f;
        [SerializeField] private bool requireConfirmation = false;

        private bool _isPlayerInZone;
        private float _timeInZone;
        private bool _isTransitioning;
        private Coroutine _transitionCoroutine;

        public void Initialize(string hallId)
        {
            targetHallId = hallId;

            // Try to find hall display name from manifest
            var manifest = GalleryManager.Instance?.Manifest;
            if (manifest != null)
            {
                var hallData = manifest.halls.Find(h => h.hallId == hallId);
                if (hallData != null && doorLabel != null)
                {
                    doorLabel.text = $"→ {hallData.displayName}";
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isTransitioning) return;

            // Only respond to the player — look for Camera or "Player" tag
            bool isPlayer = other.CompareTag("Player")
                         || other.GetComponentInChildren<Camera>() != null
                         || other.GetComponentInParent<Camera>() != null;
            if (!isPlayer) return;

            _isPlayerInZone = true;
            _timeInZone = 0f;

            if (portalEffect != null)
                portalEffect.SetActive(true);

            if (!requireConfirmation)
            {
                _transitionCoroutine = StartCoroutine(AutoTransition());
            }

            Debug.Log($"[HallDoor] Player entered door zone for: {targetHallId}");
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Hand")) return;

            _isPlayerInZone = false;
            _timeInZone = 0f;

            if (portalEffect != null)
                portalEffect.SetActive(false);

            if (_transitionCoroutine != null)
            {
                StopCoroutine(_transitionCoroutine);
                _transitionCoroutine = null;
            }
        }

        /// <summary>
        /// Called by XR interaction system when the player confirms/selects the door.
        /// </summary>
        public void OnDoorSelected()
        {
            if (_isTransitioning || string.IsNullOrEmpty(targetHallId)) return;

            _isTransitioning = true;
            StartCoroutine(GalleryManager.Instance.TransitionToHall(targetHallId));
        }

        /// <summary>
        /// Auto-transition after the player stands in the zone for a set duration.
        /// Used when requireConfirmation is false.
        /// </summary>
        private IEnumerator AutoTransition()
        {
            yield return new WaitForSeconds(activationDelay);

            if (_isPlayerInZone && !_isTransitioning)
            {
                _isTransitioning = true;
                yield return GalleryManager.Instance.TransitionToHall(targetHallId);
            }
        }
    }
}
