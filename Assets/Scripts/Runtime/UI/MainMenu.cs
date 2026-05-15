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
using UnityEngine.UI;
using TMPro;
using VRNavigator.Core;

namespace VRNavigator.UI
{
    /// <summary>
    /// Main menu displayed when the gallery application launches.
    /// Floats in front of the user with a welcome message, start button,
    /// and quick-access settings before entering the gallery.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject menuRoot;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Content")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private TextMeshProUGUI instructionsText;

        [Header("Buttons")]
        [SerializeField] private Button startButton;
        [SerializeField] private TextMeshProUGUI startButtonText;
        [SerializeField] private Button settingsButton;

        [Header("Quick Settings")]
        [SerializeField] private GameObject quickSettingsPanel;
        [SerializeField] private TMP_Dropdown locomotionDropdown;
        [SerializeField] private Toggle comfortVignetteToggle;

        [Header("Fade")]
        [SerializeField] private float fadeInDuration = 1.0f;
        [SerializeField] private float fadeOutDuration = 0.5f;

        [Header("References")]
        [SerializeField] private SettingsPanel settingsPanel;

        private bool _isVisible = true;

        private void Start()
        {
            // Wire up buttons
            if (startButton != null)
                startButton.onClick.AddListener(OnStartClicked);

            if (settingsButton != null)
                settingsButton.onClick.AddListener(OnSettingsClicked);

            // Set default text
            if (titleText != null)
                titleText.text = "🏛️ Galería Virtual";

            if (subtitleText != null)
            {
                var manifest = GalleryManager.Instance?.Manifest;
                subtitleText.text = manifest != null
                    ? manifest.galleryTitle
                    : "Historia del CITIC y la ECCI";
            }

            if (instructionsText != null)
            {
                instructionsText.text =
                    "Bienvenido a la galería virtual.\n\n" +
                    "🎮 Usa los controles o tus manos para moverte.\n" +
                    "👆 Apunta y selecciona los cuadros para ver detalles.\n" +
                    "☰ Presiona el botón de menú para pausar y ajustar.";
            }

            if (startButtonText != null)
                startButtonText.text = ">  Iniciar Recorrido";

            // Quick locomotion dropdown
            if (locomotionDropdown != null)
            {
                locomotionDropdown.ClearOptions();
                locomotionDropdown.AddOptions(new System.Collections.Generic.List<string>
                {
                    "🔵 Teletransporte (recomendado)",
                    "🟢 Movimiento Suave",
                    "🟡 Ambos"
                });
            }

            // Fade in on start
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                StartCoroutine(FadeIn());
            }

            // Show menu
            if (menuRoot != null)
                menuRoot.SetActive(true);

            // Listen for gallery load to update subtitle
            if (GalleryManager.Instance != null)
            {
                GalleryManager.Instance.OnGalleryLoaded += OnGalleryLoaded;
                GalleryManager.Instance.OnGalleryReset += OnGalleryReset;
            }
        }

        private void OnDestroy()
        {
            if (GalleryManager.Instance != null)
            {
                GalleryManager.Instance.OnGalleryLoaded -= OnGalleryLoaded;
                GalleryManager.Instance.OnGalleryReset -= OnGalleryReset;
            }
        }

        private void OnGalleryLoaded()
        {
            var manifest = GalleryManager.Instance?.Manifest;
            if (manifest != null && subtitleText != null)
            {
                subtitleText.text = manifest.galleryTitle;
            }
        }

        /// <summary>
        /// When gallery is restarted, re-show the main menu.
        /// </summary>
        private void OnGalleryReset()
        {
            Show();
        }

        public void Show()
        {
            _isVisible = true;
            if (menuRoot != null) menuRoot.SetActive(true);
            if (startButtonText != null) startButtonText.text = ">  Continuar Recorrido";
            StartCoroutine(FadeIn());
        }

        private void OnStartClicked()
        {
            // Apply quick settings
            if (locomotionDropdown != null)
            {
                GalleryManager.Instance?.GetComponent<XR.VRNavigationController>()?
                    .SetLocomotionModeFromInt(locomotionDropdown.value);
            }

            if (comfortVignetteToggle != null)
            {
                GalleryManager.Instance?.GetComponent<XR.VRNavigationController>()?
                    .SetVignetteEnabled(comfortVignetteToggle.isOn);
            }

            // Fade out and hide
            StartCoroutine(FadeOutAndHide());
        }

        private void OnSettingsClicked()
        {
            settingsPanel?.OpenPanel();
        }

        private IEnumerator FadeIn()
        {
            if (canvasGroup == null) yield break;

            float elapsed = 0f;
            while (elapsed < fadeInDuration)
            {
                elapsed += Time.deltaTime;
                canvasGroup.alpha = Mathf.Clamp01(elapsed / fadeInDuration);
                yield return null;
            }
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        private IEnumerator FadeOutAndHide()
        {
            if (canvasGroup != null)
            {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;

                float elapsed = 0f;
                while (elapsed < fadeOutDuration)
                {
                    elapsed += Time.deltaTime;
                    canvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / fadeOutDuration);
                    yield return null;
                }
                canvasGroup.alpha = 0f;
            }

            _isVisible = false;
            if (menuRoot != null) menuRoot.SetActive(false);
        }
    }
}
