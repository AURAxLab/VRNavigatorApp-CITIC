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

namespace VRNavigator.XR
{
    /// <summary>
    /// Configures the XR rig for Quest 3 gallery navigation.
    /// Sets up teleportation, smooth locomotion, and comfort settings.
    /// Attach to the XR Origin / Camera Rig root.
    /// </summary>
    public class VRNavigationController : MonoBehaviour
    {
        [Header("Locomotion Components")]
        [SerializeField] private UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationProvider teleportationProvider;
        [SerializeField] private ActionBasedContinuousMoveProvider smoothMoveProvider;
        [SerializeField] private ActionBasedSnapTurnProvider snapTurnProvider;
        [SerializeField] private ActionBasedContinuousTurnProvider smoothTurnProvider;

        [Header("Comfort Settings")]
        [SerializeField] private GameObject vignetteEffect;
        [SerializeField] private LocomotionMode currentMode = LocomotionMode.Teleport;

        [Header("Movement Settings")]
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private float snapTurnAngle = 45f;
        [SerializeField] private float smoothTurnSpeed = 60f;

        public enum LocomotionMode
        {
            Teleport = 0,
            Smooth = 1,
            Both = 2
        }

        private void Start()
        {
            // Apply initial locomotion mode
            SetLocomotionMode(currentMode);

            // Configure movement parameters
            if (smoothMoveProvider != null)
            {
                smoothMoveProvider.moveSpeed = moveSpeed;
            }

            if (snapTurnProvider != null)
            {
                snapTurnProvider.turnAmount = snapTurnAngle;
            }

            if (smoothTurnProvider != null)
            {
                smoothTurnProvider.turnSpeed = smoothTurnSpeed;
            }
        }

        /// <summary>
        /// Switch between locomotion modes at runtime (called from settings menu).
        /// </summary>
        public void SetLocomotionMode(LocomotionMode mode)
        {
            currentMode = mode;

            bool enableTeleport = mode == LocomotionMode.Teleport || mode == LocomotionMode.Both;
            bool enableSmooth = mode == LocomotionMode.Smooth || mode == LocomotionMode.Both;

            if (teleportationProvider != null)
                teleportationProvider.enabled = enableTeleport;

            if (smoothMoveProvider != null)
                smoothMoveProvider.enabled = enableSmooth;

            // Enable comfort vignette for smooth locomotion
            if (vignetteEffect != null)
                vignetteEffect.SetActive(enableSmooth);

            // Snap turn for teleport mode, smooth turn for smooth mode
            if (snapTurnProvider != null)
                snapTurnProvider.enabled = !enableSmooth;

            if (smoothTurnProvider != null)
                smoothTurnProvider.enabled = enableSmooth;

            Debug.Log($"[VRNavigation] Locomotion mode set to: {mode}");
        }

        /// <summary>
        /// Set locomotion mode from integer (for UI dropdown binding).
        /// </summary>
        public void SetLocomotionModeFromInt(int mode)
        {
            SetLocomotionMode((LocomotionMode)mode);
        }

        /// <summary>
        /// Update movement speed at runtime (called from settings slider).
        /// </summary>
        public void SetMoveSpeed(float speed)
        {
            moveSpeed = Mathf.Clamp(speed, 0.5f, 5f);
            if (smoothMoveProvider != null)
                smoothMoveProvider.moveSpeed = moveSpeed;
        }

        /// <summary>
        /// Toggle the comfort vignette independently.
        /// </summary>
        public void SetVignetteEnabled(bool enabled)
        {
            if (vignetteEffect != null)
                vignetteEffect.SetActive(enabled);
        }
    }
}
