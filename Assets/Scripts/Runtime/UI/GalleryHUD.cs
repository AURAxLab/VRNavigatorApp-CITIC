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
using VRNavigator.Core;
using VRNavigator.Data;

namespace VRNavigator.UI
{
    /// <summary>
    /// Heads-up display for the VR gallery.
    /// Shows current hall name, progress counter, and navigation hints.
    /// Attaches to a world-space Canvas that follows the player's view.
    /// </summary>
    public class GalleryHUD : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private TextMeshProUGUI hallNameText;
        [SerializeField] private TextMeshProUGUI progressText;
        [SerializeField] private TextMeshProUGUI hintText;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Behavior")]
        [SerializeField] private Transform followTarget; // Usually the VR camera
        [SerializeField] private float followDistance = 2.5f;
        [SerializeField] private float heightOffset = -0.3f;
        [SerializeField] private float followSmoothness = 3f;
        [SerializeField] private float showDuration = 5f;

        [Header("Layout")]
        [SerializeField] private float hudScale = 0.002f;

        private float _hideTimer;
        private bool _isVisible;
        private Vector3 _targetPosition;

        private void OnEnable()
        {
            if (GalleryManager.Instance != null)
            {
                GalleryManager.Instance.OnHallEntered += OnHallEntered;
                GalleryManager.Instance.OnEventViewed += OnEventViewed;
            }
        }

        private void OnDisable()
        {
            if (GalleryManager.Instance != null)
            {
                GalleryManager.Instance.OnHallEntered -= OnHallEntered;
                GalleryManager.Instance.OnEventViewed -= OnEventViewed;
            }
        }

        private void Update()
        {
            // Follow player gaze
            if (followTarget != null)
            {
                Vector3 forward = followTarget.forward;
                forward.y = 0f;
                forward.Normalize();

                _targetPosition = followTarget.position
                    + forward * followDistance
                    + Vector3.up * heightOffset;

                transform.position = Vector3.Lerp(transform.position, _targetPosition, Time.deltaTime * followSmoothness);
                transform.LookAt(followTarget.position);
                transform.Rotate(0f, 180f, 0f); // Face toward the player
            }

            // Auto-hide timer
            if (_isVisible && _hideTimer > 0f)
            {
                _hideTimer -= Time.deltaTime;
                if (_hideTimer <= 0f)
                {
                    FadeOut();
                }
            }
        }

        private void OnHallEntered(HallData hall)
        {
            if (hallNameText != null)
                hallNameText.text = hall.displayName;

            if (hintText != null)
            {
                string hint = "Apunta y selecciona los cuadros para más información";
                if (!string.IsNullOrEmpty(hall.nextHallId))
                    hint += "\nCamina hacia el portal al fondo para continuar";
                hintText.text = hint;
            }

            UpdateProgress();
            ShowTemporary();
        }

        private void OnEventViewed(EventData evt)
        {
            UpdateProgress();
        }

        private void UpdateProgress()
        {
            if (progressText == null || GalleryManager.Instance?.Manifest == null) return;

            int total = GalleryManager.Instance.Manifest.events.Count;
            int visited = GalleryManager.Instance.TotalEventsVisited;
            progressText.text = $"Explorado: {visited}/{total}";
        }

        private void ShowTemporary()
        {
            _isVisible = true;
            _hideTimer = showDuration;

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
            }
        }

        private void FadeOut()
        {
            _isVisible = false;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
            }
        }

        /// <summary>
        /// Manually show the HUD (e.g., when the player presses the menu button).
        /// </summary>
        public void Show()
        {
            ShowTemporary();
        }
    }
}
