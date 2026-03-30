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
using UnityEngine.SceneManagement;

namespace VRNavigator.UI
{
    /// <summary>
    /// A wrist or floating menu to change VR settings such as Locomotion type
    /// and to reset the entire VR sequence back to the beginning.
    /// </summary>
    public class PlayerMenu : MonoBehaviour
    {
        [Header("References")]
        public GameObject locomotionMenuCanvas;
        public Toggle smoothLocomotionToggle;
        public Toggle teleportLocomotionToggle;
        public Button restartButton;
        
        [Header("Components")]
        public Core.VRTunnelingVignette tunnelingVignette;
        public Core.VRTeleportLaser teleportLaser;
        public Core.SpeedBooster speedBooster; // Script you created earlier

        private bool _isMenuActive = false;

        private void Start()
        {
            // Canvas setup
            if (locomotionMenuCanvas != null)
                locomotionMenuCanvas.SetActive(_isMenuActive);

            // Listeners
            if (smoothLocomotionToggle != null)
                smoothLocomotionToggle.onValueChanged.AddListener(OnSmoothChanged);
            
            if (teleportLocomotionToggle != null)
                teleportLocomotionToggle.onValueChanged.AddListener(OnTeleportChanged);
                
            if (restartButton != null)
                restartButton.onClick.AddListener(OnRestartClicked);

            // Default
            OnSmoothChanged(true);
        }

        private void Update()
        {
            // Toggle menu mapping (Left Menu Button on Meta Quest or Keyboard 'Tab')
            bool toggleMenu = false;

            #if ENABLE_INPUT_SYSTEM
            try {
                if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.tabKey.wasPressedThisFrame)
                    toggleMenu = true;
            } catch { }
            #endif

            #if ENABLE_LEGACY_INPUT_MANAGER
            try { if (Input.GetKeyDown(KeyCode.Tab)) toggleMenu = true; } catch { }
            #endif

            try {
                var inputType = System.Type.GetType("OVRInput, Assembly-CSharp");
                if (inputType != null) {
                    var buttonType = System.Type.GetType("OVRInput+Button, Assembly-CSharp");
                    if (buttonType != null) {
                        object startBtn = System.Enum.Parse(buttonType, "Start");
                        var getDown = inputType.GetMethod("GetDown", new System.Type[] { buttonType });
                        if (getDown != null && (bool)getDown.Invoke(null, new object[] { startBtn }))
                            toggleMenu = true;
                    }
                }
            } catch { }

            if (toggleMenu)
            {
                _isMenuActive = !_isMenuActive;
                if (locomotionMenuCanvas != null)
                {
                    locomotionMenuCanvas.SetActive(_isMenuActive);
                    
                    // Reposition menu in front of user when opened
                    if (_isMenuActive && Camera.main != null)
                    {
                        Transform cam = Camera.main.transform;
                        locomotionMenuCanvas.transform.position = cam.position + cam.forward * 1.5f;
                        locomotionMenuCanvas.transform.rotation = Quaternion.LookRotation(locomotionMenuCanvas.transform.position - cam.position);
                    }
                }
            }
        }

        private void OnSmoothChanged(bool isOn)
        {
            if (isOn)
            {
                if (tunnelingVignette) tunnelingVignette.SetEnabled(true);
                if (teleportLaser) teleportLaser.SetEnabled(false);
                if (speedBooster) speedBooster.enabled = true; // Enable free movement
            }
        }

        private void OnTeleportChanged(bool isOn)
        {
            if (isOn)
            {
                if (tunnelingVignette) tunnelingVignette.SetEnabled(false);
                if (teleportLaser) teleportLaser.SetEnabled(true);
                if (speedBooster) speedBooster.enabled = false; // Disable smooth move
            }
        }

        private void OnRestartClicked()
        {
            Debug.Log("[PlayerMenu] Reloading VR Scene...");
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
