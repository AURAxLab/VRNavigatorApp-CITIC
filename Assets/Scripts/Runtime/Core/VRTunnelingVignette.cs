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
    /// Creates a black vignette effect on the edges of the screen when moving or turning,
    /// a common technique to reduce VR motion sickness.
    /// Operates independently of post-processing stacks by attaching a quad to the camera.
    /// </summary>
    public class VRTunnelingVignette : MonoBehaviour
    {
        [Tooltip("Max opacity of the vignette (0 to 1)")]
        public float maxAlpha = 0.95f;
        [Tooltip("Speed threshold to start vignette")]
        public float minSpeed = 0.5f;
        [Tooltip("Speed at which vignette reaches maximum opacity")]
        public float maxSpeed = 4.0f;
        [Tooltip("How fast the vignette fades in and out")]
        public float fadeSpeed = 5.0f;

        private GameObject _vignetteQuad;
        private Material _vignetteMat;
        private Renderer _vignetteRenderer;
        private Vector3 _lastPos;
        private float _currentAlpha = 0f;
        private bool _isActive = true;

        public void SetEnabled(bool state)
        {
            _isActive = state;
            if (!state && _vignetteQuad != null)
            {
                _vignetteQuad.SetActive(false);
            }
        }

        private void Start()
        {
            _lastPos = transform.position;

            // Create a child Quad close to the camera near clip plane
            _vignetteQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _vignetteQuad.name = "VR_TunnelingVignette";
            Destroy(_vignetteQuad.GetComponent<Collider>());
            _vignetteQuad.transform.SetParent(Camera.main != null ? Camera.main.transform : transform, false);
            
            // Position at Z=0.15 (just past near clip plane)
            _vignetteQuad.transform.localPosition = new Vector3(0, 0, 0.15f);
            // Scale to fill FOV
            _vignetteQuad.transform.localScale = new Vector3(10f, 10f, 1f);

            // Procedural vignette material (Unlit Transparent)
            Shader shader = Shader.Find("Hidden/Internal-Colored"); // Fallback simple transparent
            _vignetteMat = new Material(shader) {
                color = new Color(0, 0, 0, 0)
            };
            
            // Set rendering states for simple alpha blending
            _vignetteMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _vignetteMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _vignetteMat.SetInt("_ZWrite", 0);
            _vignetteMat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
            _vignetteMat.renderQueue = 3000; // Transparent queue

            _vignetteQuad.GetComponent<Renderer>().sharedMaterial = _vignetteMat;
            _vignetteRenderer = _vignetteQuad.GetComponent<Renderer>();

            // Create procedural vignette texture
            Texture2D tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(128, 128);
            for (int y = 0; y < 256; y++)
            {
                for (int x = 0; x < 256; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center) / 128f;
                    // Tunnel logic: transparent inside, black outside
                    float alpha = Mathf.SmoothStep(0.2f, 0.9f, dist);
                    tex.SetPixel(x, y, new Color(0, 0, 0, alpha));
                }
            }
            tex.Apply();
            _vignetteMat.mainTexture = tex;
        }

        private void Update()
        {
            if (!_isActive || _vignetteQuad == null) return;
            _vignetteQuad.SetActive(true);

            // Calculate apparent speed (units per second)
            float distMoved = Vector3.Distance(transform.position, _lastPos);
            float speed = distMoved / Time.deltaTime;
            _lastPos = transform.position;

            // Target opacity based on speed
            float targetAlpha = 0f;
            if (speed > minSpeed)
            {
                float t = Mathf.InverseLerp(minSpeed, maxSpeed, speed);
                targetAlpha = Mathf.Lerp(0f, maxAlpha, t);
            }

            // Smooth fade
            _currentAlpha = Mathf.Lerp(_currentAlpha, targetAlpha, Time.deltaTime * fadeSpeed);
            
            // Only update material if alpha is meaningful
            if (_currentAlpha > 0.01f || targetAlpha > 0f)
            {
                _vignetteRenderer.enabled = true;
                _vignetteMat.color = new Color(0, 0, 0, _currentAlpha);
            }
            else
            {
                _vignetteRenderer.enabled = false;
            }
        }
    }
}
