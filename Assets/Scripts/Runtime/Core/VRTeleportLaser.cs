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
    /// Simple Teleportation Laser for VR pointing.
    /// Uses LineRenderer to show a teleport arc and instantiates a target indicator
    /// before teleporting the attached Rig.
    /// </summary>
    public class VRTeleportLaser : MonoBehaviour
    {
        [Tooltip("The XR Rig or PlayerController to move upon teleport. If null, moves this object.")]
        public Transform playerRig;
        
        [Tooltip("Max teleport distance")]
        public float maxDistance = 15f;
        
        [Tooltip("Layer mask for teleport and UI. Default hits everything.")]
        public LayerMask floorMask = ~0;

        private LineRenderer _line;
        private GameObject _indicator;
        private bool _isActive = false;

        public void SetEnabled(bool state)
        {
            _isActive = state;
            if (_line) _line.enabled = false;
            if (_indicator) _indicator.SetActive(false);
        }

        private void Start()
        {
            if (playerRig == null) playerRig = transform;

            // Setup LineRenderer
            _line = gameObject.AddComponent<LineRenderer>();
            _line.startWidth = 0.02f;
            _line.endWidth = 0.05f;
            _line.material = new Material(Shader.Find("Sprites/Default"));
            _line.startColor = new Color(0.2f, 0.8f, 1f, 0.8f);
            _line.endColor = new Color(0.2f, 0.8f, 1f, 0.2f);
            _line.positionCount = 2;
            _line.enabled = false;

            // Create Indicator Ring
            _indicator = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _indicator.name = "VR_TeleportIndicator";
            Destroy(_indicator.GetComponent<Collider>());
            _indicator.transform.localScale = new Vector3(0.5f, 0.01f, 0.5f);
            _indicator.GetComponent<Renderer>().sharedMaterial = _line.material;
            _indicator.SetActive(false);
        }

        private void Update()
        {
            if (!_isActive) return;

            // Simple input checking for Right Trigger or Mouse Click
            bool triggerPressed = false;
            bool triggerReleased = false;

            #if ENABLE_INPUT_SYSTEM
            try {
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (mouse != null) {
                    triggerPressed = mouse.leftButton.isPressed;
                    triggerReleased = mouse.leftButton.wasReleasedThisFrame;
                }
            } catch { } // Ignore new input failures
            #endif

            #if ENABLE_LEGACY_INPUT_MANAGER
            try {
                triggerPressed = triggerPressed || Input.GetMouseButton(0);
                triggerReleased = triggerReleased || Input.GetMouseButtonUp(0);
            } catch { }
            #endif

            // OVR Input Check if available via reflection to keep agnostic
            try {
                var inputType = System.Type.GetType("OVRInput, Assembly-CSharp");
                if (inputType != null) {
                    // Try OVRInput.Get(RawButton.RIndexTrigger)
                    var rawButtonType = System.Type.GetType("OVRInput+RawButton, Assembly-CSharp");
                    if (rawButtonType != null) {
                        object triggerVal = System.Enum.Parse(rawButtonType, "RIndexTrigger");
                        var getMethod = inputType.GetMethod("Get", new System.Type[] { rawButtonType });
                        var getDownMethod = inputType.GetMethod("GetUp", new System.Type[] { rawButtonType });
                        
                        if (getMethod != null && (bool)getMethod.Invoke(null, new object[] { triggerVal }))
                            triggerPressed = true;
                        if (getDownMethod != null && (bool)getDownMethod.Invoke(null, new object[] { triggerVal }))
                            triggerReleased = true;
                    }
                }
            } catch { }

            // Raycast Logic
            if (triggerPressed)
            {
                // In Editor without VR, shoot ray from Mouse. In VR, shoot from controller forward.
                Ray ray = new Ray(transform.position, transform.forward);
                if (Camera.main != null && !UnityEngine.XR.XRSettings.isDeviceActive)
                {
                    ray = Camera.main.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f, 0));
                }

                if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, floorMask))
                {
                    _line.enabled = true;
                    _line.SetPosition(0, ray.origin);
                    _line.SetPosition(1, hit.point);

                    _indicator.SetActive(true);
                    _indicator.transform.position = hit.point + Vector3.up * 0.05f;

                    if (triggerReleased)
                    {
                        var btn = hit.collider.GetComponent<VRNavigator.UI.SimpleInvokeButton>();
                        var door = hit.collider.GetComponentInParent<VRNavigator.Core.HallDoorTrigger>();
                        if (btn != null)
                        {
                            btn.InvokeAction();
                        }
                        else if (door != null)
                        {
                            door.OnDoorSelected();
                        }
                        else
                        {
                            // Execute Teleport
                            Vector3 offset = playerRig.position - Camera.main.transform.position;
                            offset.y = 0; // Keep ground level
                            playerRig.position = hit.point + offset;
                        }
                    }
                }
                else
                {
                    _line.enabled = false;
                    _indicator.SetActive(false);
                }
            }
            else
            {
                _line.enabled = false;
                _indicator.SetActive(false);
            }
        }
    }
}
