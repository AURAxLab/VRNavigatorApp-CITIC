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
    /// Forces fast movement speed on ANY locomotion provider found in the scene.
    /// Works with OVRPlayerController, CharacterController, XR Simulator, and manual WASD.
    /// Attach to the same GameObject as your XR Rig or OVRPlayerController.
    /// </summary>
    public class SpeedBooster : MonoBehaviour
    {
        [Header("Movement Speed")]
        [Tooltip("Movement speed in meters per second")]
        public float speed = 8f;

        [Header("Sprint")]
        [Tooltip("Sprint multiplier when holding Left Shift")]
        public float sprintMultiplier = 2.5f;

        private CharacterController _cc;
        private bool _hasOVR;
        private MonoBehaviour _ovrController;

        private void Start()
        {
            _cc = GetComponentInChildren<CharacterController>();

            // Try to find OVRPlayerController and force its speed
            _ovrController = GetComponentInChildren(typeof(MonoBehaviour)) as MonoBehaviour;
            foreach (var comp in GetComponentsInChildren<MonoBehaviour>())
            {
                if (comp.GetType().Name == "OVRPlayerController")
                {
                    _ovrController = comp;
                    _hasOVR = true;
                    // Force high acceleration and speed via reflection
                    var accelField = comp.GetType().GetField("Acceleration");
                    var dampField = comp.GetType().GetField("Damping");
                    if (accelField != null) accelField.SetValue(comp, 0.15f);
                    if (dampField != null) dampField.SetValue(comp, 0.05f);
                    Debug.Log("[SpeedBooster] OVRPlayerController found — speed boosted!");
                    break;
                }
                
                // Also catch XR Toolkit ContinuousMoveProviders
                if (comp.GetType().Name.Contains("MoveProvider"))
                {
                    var prop = comp.GetType().GetProperty("moveSpeed");
                    var field = comp.GetType().GetField("m_MoveSpeed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    
                    if (prop != null) prop.SetValue(comp, speed);
                    else if (field != null) field.SetValue(comp, speed);
                    
                    Debug.Log($"[SpeedBooster] XR MoveProvider found — forced speed to {speed}");
                }
            }

            // Also boost any CharacterController
            if (_cc != null)
            {
                // Remove speed cap if any
                _cc.minMoveDistance = 0f;
            }

            Debug.Log($"[SpeedBooster] Active. Speed={speed}, Sprint={speed * sprintMultiplier}");
        }

        private void Update()
        {
            // Manual WASD movement that ALWAYS works, regardless of XR system
            float h = 0, v = 0, ud = 0;
            bool sprint = false;

            // Works with BOTH old and new input systems
            try
            {
                #if ENABLE_INPUT_SYSTEM
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null)
                {
                    if (kb.wKey.isPressed) v += 1;
                    if (kb.sKey.isPressed) v -= 1;
                    if (kb.dKey.isPressed) h += 1;
                    if (kb.aKey.isPressed) h -= 1;
                    if (kb.eKey.isPressed) ud += 1;
                    if (kb.qKey.isPressed) ud -= 1;
                    sprint = kb.leftShiftKey.isPressed;
                }
                #endif
            }
            catch { }

            #if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                h += Input.GetAxis("Horizontal");
                v += Input.GetAxis("Vertical");
                sprint = sprint || Input.GetKey(KeyCode.LeftShift);
            }
            catch { }
            #endif

            if (Mathf.Abs(h) < 0.01f && Mathf.Abs(v) < 0.01f && Mathf.Abs(ud) < 0.01f)
                return;

            float currentSpeed = sprint ? speed * sprintMultiplier : speed;
            Vector3 cam = Camera.main != null ? Camera.main.transform.forward : transform.forward;
            Vector3 camRight = Camera.main != null ? Camera.main.transform.right : transform.right;

            // Keep movement horizontal
            cam.y = 0; cam.Normalize();
            camRight.y = 0; camRight.Normalize();

            Vector3 move = (cam * v + camRight * h + Vector3.up * ud) * currentSpeed * Time.deltaTime;

            if (_cc != null)
            {
                _cc.Move(move);
            }
            else
            {
                transform.position += move;
            }
        }
    }
}
