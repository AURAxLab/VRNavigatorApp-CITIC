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
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace VRNavigator
{
    /// <summary>
    /// A simple utility to allow WASD/Mouse movement in the Unity Editor
    /// compatible with the New Input System.
    /// Just attach this to your XR Origin or Main Camera!
    /// </summary>
    public class EditorDebugMovement : MonoBehaviour
    {
        [Header("Settings")]
        public float moveSpeed = 12f;
        public float lookSpeed = 0.5f;
        public bool requireRightClickToLook = true;

        private float rotationX = 0f;
        private float rotationY = 0f;

        private void Start()
        {
            Vector3 euler = transform.localEulerAngles;
            rotationX = euler.x;
            rotationY = euler.y;
        }

        private void Update()
        {
            #if UNITY_EDITOR
            
            // Safety check for New Input System
            if (Mouse.current == null || Keyboard.current == null) return;

            // 1. LOOK AROUND (Mouse)
            if (!requireRightClickToLook || Mouse.current.rightButton.isPressed)
            {
                rotationY += Mouse.current.delta.x.ReadValue() * lookSpeed;
                rotationX -= Mouse.current.delta.y.ReadValue() * lookSpeed;
                rotationX = Mathf.Clamp(rotationX, -90f, 90f);

                transform.localRotation = Quaternion.Euler(rotationX, rotationY, 0);
            }

            // 2. MOVE AROUND (WASD / Arrows)
            var kb = Keyboard.current;
            float moveForward = 0f;
            float moveRight = 0f;

            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveForward += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveForward -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveRight += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveRight -= 1f;

            moveForward *= moveSpeed * Time.deltaTime;
            moveRight *= moveSpeed * Time.deltaTime;

            // Optional: Move up and down with Q and E
            float moveUp = 0f;
            if (kb.eKey.isPressed) moveUp = moveSpeed * Time.deltaTime;
            if (kb.qKey.isPressed) moveUp = -moveSpeed * Time.deltaTime;

            // Apply movement pushing forward/right relative to where we are looking
            Vector3 moveDir = (transform.forward * moveForward) + (transform.right * moveRight) + (transform.up * moveUp);
            transform.position += moveDir;

            #endif
        }
    }
}
