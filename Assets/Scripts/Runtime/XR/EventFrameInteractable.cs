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
using UnityEngine.XR.Interaction.Toolkit;
using VRNavigator.Core;

namespace VRNavigator.XR
{
    /// <summary>
    /// Handles gaze and ray interaction with gallery event frames.
    /// Bridges XR Interaction Toolkit events to EventDisplay methods.
    /// Attach to each EventFrame prefab alongside XRSimpleInteractable.
    /// </summary>
    [RequireComponent(typeof(UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable))]
    public class EventFrameInteractable : MonoBehaviour
    {
        [Header("Feedback")]
        [SerializeField] private AudioClip hoverSound;
        [SerializeField] private AudioClip selectSound;
        [SerializeField] private AudioSource feedbackAudioSource;

        [Header("Visual Feedback")]
        [SerializeField] private Renderer frameRenderer;
        [SerializeField] private Color highlightColor = new Color(0.83f, 0.69f, 0.22f, 1f); // Gold
        [SerializeField] private float highlightEmission = 0.3f;

        private UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable _interactable;
        private EventDisplay _eventDisplay;
        private Color _originalColor;
        private Material _frameMaterial;

        private void Awake()
        {
            _interactable = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
            _eventDisplay = GetComponent<EventDisplay>();

            if (frameRenderer != null)
            {
                _frameMaterial = frameRenderer.material;
                _originalColor = _frameMaterial.color;
            }
        }

        private void OnEnable()
        {
            if (_interactable != null)
            {
                _interactable.hoverEntered.AddListener(OnHoverEnter);
                _interactable.hoverExited.AddListener(OnHoverExit);
                _interactable.selectEntered.AddListener(OnSelectEnter);
            }
        }

        private void OnDisable()
        {
            if (_interactable != null)
            {
                _interactable.hoverEntered.RemoveListener(OnHoverEnter);
                _interactable.hoverExited.RemoveListener(OnHoverExit);
                _interactable.selectEntered.RemoveListener(OnSelectEnter);
            }
        }

        private void OnHoverEnter(HoverEnterEventArgs args)
        {
            _eventDisplay?.OnGazeEnter();

            // Highlight frame
            if (_frameMaterial != null)
            {
                _frameMaterial.color = highlightColor;
                _frameMaterial.EnableKeyword("_EMISSION");
                _frameMaterial.SetColor("_EmissionColor", highlightColor * highlightEmission);
            }

            // Play hover sound
            if (hoverSound != null && feedbackAudioSource != null)
            {
                feedbackAudioSource.PlayOneShot(hoverSound, 0.5f);
            }
        }

        private void OnHoverExit(HoverExitEventArgs args)
        {
            _eventDisplay?.OnGazeExit();

            // Remove highlight
            if (_frameMaterial != null)
            {
                _frameMaterial.color = _originalColor;
                _frameMaterial.SetColor("_EmissionColor", Color.black);
            }
        }

        private void OnSelectEnter(SelectEnterEventArgs args)
        {
            _eventDisplay?.OnSelect();

            // Play select sound
            if (selectSound != null && feedbackAudioSource != null)
            {
                feedbackAudioSource.PlayOneShot(selectSound, 0.7f);
            }

            // Haptic feedback on the controller that selected
            if (args.interactorObject is UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInputInteractor controllerInteractor)
            {
                controllerInteractor.xrController?.SendHapticImpulse(0.5f, 0.1f);
            }
        }

        private void OnDestroy()
        {
            if (_frameMaterial != null)
                Destroy(_frameMaterial);
        }
    }
}
