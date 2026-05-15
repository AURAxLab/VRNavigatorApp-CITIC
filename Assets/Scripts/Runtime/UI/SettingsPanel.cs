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
using TMPro;
using VRNavigator.Core;
using VRNavigator.XR;

namespace VRNavigator.UI
{
    /// <summary>
    /// In-VR settings panel that also serves as the main menu.
    /// Appears as a world-space panel, summoned via the menu button on the controller.
    /// Includes navigation, comfort settings, accessibility, and gallery restart.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Tab Buttons")]
        [SerializeField] private Button menuTabButton;
        [SerializeField] private Button settingsTabButton;
        [SerializeField] private Button accessibilityTabButton;

        [Header("Tab Panels")]
        [SerializeField] private GameObject menuTabPanel;
        [SerializeField] private GameObject settingsTabPanel;
        [SerializeField] private GameObject accessibilityTabPanel;

        [Header("Main Menu")]
        [SerializeField] private TextMeshProUGUI galleryTitleText;
        [SerializeField] private TextMeshProUGUI progressSummaryText;
        [SerializeField] private Transform hallButtonContainer;
        [SerializeField] private GameObject hallButtonPrefab;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button resumeButton;

        [Header("Locomotion")]
        [SerializeField] private TMP_Dropdown locomotionDropdown;
        [SerializeField] private Slider moveSpeedSlider;
        [SerializeField] private TextMeshProUGUI moveSpeedLabel;

        [Header("Comfort")]
        [SerializeField] private Toggle vignetteToggle;
        [SerializeField] private Toggle snapTurnToggle;

        [Header("Audio")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Slider narrationVolumeSlider;
        [SerializeField] private Slider ambientVolumeSlider;
        [SerializeField] private TextMeshProUGUI masterVolumeLabel;

        [Header("Language")]
        [SerializeField] private TMP_Dropdown languageDropdown;

        [Header("Accessibility")]
        [SerializeField] private Slider textSizeSlider;
        [SerializeField] private TextMeshProUGUI textSizeLabel;
        [SerializeField] private Toggle highContrastToggle;
        [SerializeField] private Toggle subtitlesToggle;
        [SerializeField] private Toggle reducedMotionToggle;
        [SerializeField] private Slider gazeHoldTimeSlider;
        [SerializeField] private TextMeshProUGUI gazeHoldTimeLabel;

        [Header("References")]
        [SerializeField] private VRNavigationController navigationController;
        [SerializeField] private Audio.AmbientAudioManager audioManager;

        private bool _isOpen;
        private int _activeTab; // 0=menu, 1=settings, 2=accessibility

        // Accessibility state (public for other components to read)
        public static float TextSizeMultiplier { get; private set; } = 1.0f;
        public static bool HighContrastEnabled { get; private set; } = false;
        public static bool SubtitlesEnabled { get; private set; } = true;
        public static bool ReducedMotionEnabled { get; private set; } = false;

        private void Start()
        {
            // Tab buttons
            if (menuTabButton != null)
                menuTabButton.onClick.AddListener(() => SwitchTab(0));
            if (settingsTabButton != null)
                settingsTabButton.onClick.AddListener(() => SwitchTab(1));
            if (accessibilityTabButton != null)
                accessibilityTabButton.onClick.AddListener(() => SwitchTab(2));

            // Main menu buttons
            if (restartButton != null)
                restartButton.onClick.AddListener(OnRestartClicked);
            if (resumeButton != null)
                resumeButton.onClick.AddListener(ClosePanel);

            // Initialize locomotion dropdown
            if (locomotionDropdown != null)
            {
                locomotionDropdown.ClearOptions();
                locomotionDropdown.AddOptions(new System.Collections.Generic.List<string>
                {
                    "Teletransporte",
                    "Movimiento Suave",
                    "Ambos"
                });
                locomotionDropdown.onValueChanged.AddListener(OnLocomotionChanged);
            }

            if (languageDropdown != null)
            {
                languageDropdown.ClearOptions();
                languageDropdown.AddOptions(new System.Collections.Generic.List<string>
                {
                    "Español",
                    "English"
                });
            }

            // Initialize slider ranges
            if (moveSpeedSlider != null)
            {
                moveSpeedSlider.minValue = 0.5f;
                moveSpeedSlider.maxValue = 5f;
                moveSpeedSlider.value = 2f;
                moveSpeedSlider.onValueChanged.AddListener(OnMoveSpeedChanged);
            }

            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.minValue = 0f;
                masterVolumeSlider.maxValue = 1f;
                masterVolumeSlider.value = 1f;
                masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
            }

            if (narrationVolumeSlider != null)
            {
                narrationVolumeSlider.minValue = 0f;
                narrationVolumeSlider.maxValue = 1f;
                narrationVolumeSlider.value = 0.8f;
            }

            if (ambientVolumeSlider != null)
            {
                ambientVolumeSlider.minValue = 0f;
                ambientVolumeSlider.maxValue = 1f;
                ambientVolumeSlider.value = 0.3f;
                ambientVolumeSlider.onValueChanged.AddListener(OnAmbientVolumeChanged);
            }

            // Initialize comfort toggles
            if (vignetteToggle != null)
                vignetteToggle.onValueChanged.AddListener(OnVignetteChanged);
            if (snapTurnToggle != null)
                snapTurnToggle.isOn = true; // Default snap turn on for comfort

            // Initialize accessibility
            if (textSizeSlider != null)
            {
                textSizeSlider.minValue = 0.8f;
                textSizeSlider.maxValue = 1.6f;
                textSizeSlider.value = 1.0f;
                textSizeSlider.onValueChanged.AddListener(OnTextSizeChanged);
            }

            if (highContrastToggle != null)
                highContrastToggle.onValueChanged.AddListener(OnHighContrastChanged);
            if (subtitlesToggle != null)
            {
                subtitlesToggle.isOn = true;
                subtitlesToggle.onValueChanged.AddListener(OnSubtitlesChanged);
            }
            if (reducedMotionToggle != null)
                reducedMotionToggle.onValueChanged.AddListener(OnReducedMotionChanged);

            if (gazeHoldTimeSlider != null)
            {
                gazeHoldTimeSlider.minValue = 0.3f;
                gazeHoldTimeSlider.maxValue = 3.0f;
                gazeHoldTimeSlider.value = 1.0f;
                gazeHoldTimeSlider.onValueChanged.AddListener(OnGazeHoldTimeChanged);
            }

            // Start hidden, default to menu tab
            if (panelRoot != null)
                panelRoot.SetActive(false);

            SwitchTab(0);
        }

        #region Panel Visibility

        /// <summary>
        /// Toggle the settings panel visibility.
        /// Call this from the controller menu button binding.
        /// Opens to the main menu tab by default.
        /// </summary>
        public void TogglePanel()
        {
            if (_isOpen)
                ClosePanel();
            else
                OpenPanel();
        }

        public void OpenPanel()
        {
            _isOpen = true;
            if (panelRoot != null)
                panelRoot.SetActive(true);

            // Refresh the menu tab data
            RefreshMenuTab();
            SwitchTab(0);
        }

        public void ClosePanel()
        {
            _isOpen = false;
            if (panelRoot != null)
                panelRoot.SetActive(false);
        }

        #endregion

        #region Tab System

        private void SwitchTab(int tabIndex)
        {
            _activeTab = tabIndex;

            // Toggle tab panels
            if (menuTabPanel != null) menuTabPanel.SetActive(tabIndex == 0);
            if (settingsTabPanel != null) settingsTabPanel.SetActive(tabIndex == 1);
            if (accessibilityTabPanel != null) accessibilityTabPanel.SetActive(tabIndex == 2);
        }

        #endregion

        #region Main Menu

        private void RefreshMenuTab()
        {
            var manager = GalleryManager.Instance;
            if (manager == null || manager.Manifest == null) return;

            // Gallery title
            if (galleryTitleText != null)
                galleryTitleText.text = manager.Manifest.galleryTitle;

            // Progress summary
            if (progressSummaryText != null)
            {
                int total = manager.Manifest.events.Count;
                int visited = manager.TotalEventsVisited;
                string hallName = manager.CurrentHall?.displayName ?? "—";
                progressSummaryText.text = $"📍 {hallName}  •  Explorado: {visited}/{total}";
            }

            // Build hall buttons
            BuildHallButtons();
        }

        private void BuildHallButtons()
        {
            if (hallButtonContainer == null || hallButtonPrefab == null) return;

            var manager = GalleryManager.Instance;
            if (manager?.Manifest?.halls == null) return;

            // Clear existing buttons
            foreach (Transform child in hallButtonContainer)
            {
                Destroy(child.gameObject);
            }

            // Create a button for each hall
            foreach (var hall in manager.Manifest.halls)
            {
                var buttonObj = Instantiate(hallButtonPrefab, hallButtonContainer);
                var buttonText = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
                if (buttonText != null)
                {
                    bool isCurrent = manager.CurrentHall?.hallId == hall.hallId;
                    string prefix = isCurrent ? "> " : "  ";
                    buttonText.text = $"{prefix}{hall.displayName}";
                }

                var button = buttonObj.GetComponent<Button>();
                if (button != null)
                {
                    string hallId = hall.hallId; // Capture for closure
                    button.onClick.AddListener(() =>
                    {
                        manager.GoToHall(hallId);
                        ClosePanel();
                    });
                }
            }
        }

        private void OnRestartClicked()
        {
            GalleryManager.Instance?.RestartGallery();
            ClosePanel();
        }

        #endregion

        #region Settings Callbacks

        private void OnLocomotionChanged(int value)
        {
            navigationController?.SetLocomotionModeFromInt(value);
        }

        private void OnMoveSpeedChanged(float value)
        {
            navigationController?.SetMoveSpeed(value);
            if (moveSpeedLabel != null)
                moveSpeedLabel.text = $"{value:F1} m/s";
        }

        private void OnMasterVolumeChanged(float value)
        {
            AudioListener.volume = value;
            if (masterVolumeLabel != null)
                masterVolumeLabel.text = $"{Mathf.RoundToInt(value * 100)}%";
        }

        private void OnAmbientVolumeChanged(float value)
        {
            audioManager?.SetAmbientVolume(value);
        }

        private void OnVignetteChanged(bool enabled)
        {
            navigationController?.SetVignetteEnabled(enabled);
        }

        #endregion

        #region Accessibility Callbacks

        private void OnTextSizeChanged(float value)
        {
            TextSizeMultiplier = value;
            if (textSizeLabel != null)
                textSizeLabel.text = $"{Mathf.RoundToInt(value * 100)}%";

            Debug.Log($"[SettingsPanel] Text size multiplier: {value:F1}x");
        }

        private void OnHighContrastChanged(bool enabled)
        {
            HighContrastEnabled = enabled;
            Debug.Log($"[SettingsPanel] High contrast: {enabled}");
        }

        private void OnSubtitlesChanged(bool enabled)
        {
            SubtitlesEnabled = enabled;
            Debug.Log($"[SettingsPanel] Subtitles: {enabled}");
        }

        private void OnReducedMotionChanged(bool enabled)
        {
            ReducedMotionEnabled = enabled;
            Debug.Log($"[SettingsPanel] Reduced motion: {enabled}");
        }

        private void OnGazeHoldTimeChanged(float value)
        {
            if (gazeHoldTimeLabel != null)
                gazeHoldTimeLabel.text = $"{value:F1}s";

            Debug.Log($"[SettingsPanel] Gaze hold time: {value:F1}s");
        }

        #endregion
    }
}
