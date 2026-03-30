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
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Video;
using VRNavigator.Data;

namespace VRNavigator.Core
{
    /// <summary>
    /// Displays a single historical event on a gallery wall.
    /// Supports three media types: photo, illustration (static images), and video.
    /// Manages the frame visual, media loading, info panel, voiceover, and narration.
    /// Attach to the EventFrame prefab.
    /// </summary>
    public class EventDisplay : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Renderer imageRenderer;
        [SerializeField] private TMPro.TextMeshProUGUI titleText;
        [SerializeField] private TMPro.TextMeshProUGUI dateText;
        [SerializeField] private TMPro.TextMeshProUGUI summaryText;
        [SerializeField] private GameObject detailPanel;
        [SerializeField] private TMPro.TextMeshProUGUI detailDescriptionText;
        [SerializeField] private TMPro.TextMeshProUGUI creditText;

        [Header("Detail Panel Settings")]
        [SerializeField] private UnityEngine.UI.Image detailPanelBackground;
        [SerializeField] private Color detailBackgroundColor = new Color(0.05f, 0.05f, 0.1f, 0.92f);
        [SerializeField] private float detailTitleFontSize = 42f;
        [SerializeField] private float detailBodyFontSize = 36f;

        [Header("Visual Settings")]
        [SerializeField] private float imageWidth = 1.2f;
        [SerializeField] private float imageHeight = 0.9f;
        [SerializeField] private Material imageMaterialTemplate;

        [Header("Video Settings")]
        [SerializeField] private VideoPlayer videoPlayer;
        [SerializeField] private int videoRenderTextureWidth = 1920;
        [SerializeField] private int videoRenderTextureHeight = 1080;
        [SerializeField] private GameObject videoPlayIcon;
        [SerializeField] private GameObject videoPauseIcon;

        [Header("Voiceover")]
        [SerializeField] private AudioSource voiceoverAudioSource;
        [SerializeField] private GameObject voiceoverIndicator;
        [SerializeField] private TMPro.TextMeshProUGUI voiceoverStatusText;

        [Header("Interaction")]
        [SerializeField] private GameObject interactionHighlight;
        [SerializeField] private AudioSource narrationAudioSource;
        [SerializeField] private GameObject visitedIndicator;

        [Header("Proximity")]
        [Tooltip("Distance at which video auto-play triggers (meters)")]
        [SerializeField] private float autoplayProximity = 3.0f;

        [Header("Animation")]
        [SerializeField] private float revealDelay = 0.3f;
        [SerializeField] private AnimationCurve revealCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        private EventData _eventData;
        private bool _isDetailOpen;
        private bool _isVideoPlaying;
        private Material _imageMaterial;
        private Texture2D _loadedTexture;
        private RenderTexture _videoRenderTexture;
        private bool _videoReady;
        private bool _proximityAutoplayTriggered;
        private Transform _playerHead;

        // Static event for AudioFocus
        public static event System.Action<EventDisplay> OnMediaStarted;
        public static event System.Action<EventDisplay> OnMediaStopped;

        // Media type constants
        private const string MEDIA_PHOTO = "photo";
        private const string MEDIA_ILLUSTRATION = "illustration";
        private const string MEDIA_VIDEO = "video";

        /// <summary>
        /// Initialize this display with event data. Called by GalleryManager during hall building.
        /// </summary>
        public void Initialize(EventData data)
        {
            _eventData = data;

            // Set plaque text with enhanced readability
            if (titleText != null)
            {
                titleText.text = data.title;
                titleText.enableAutoSizing = true;
                titleText.fontSizeMin = 20f;
                titleText.fontSizeMax = 50f;
            }
            if (dateText != null) dateText.text = data.dateDisplay;
            if (summaryText != null)
            {
                summaryText.text = data.summary;
                summaryText.enableAutoSizing = true;
                summaryText.fontSizeMin = 18f;
                summaryText.fontSizeMax = 36f;
            }
            if (detailDescriptionText != null)
            {
                detailDescriptionText.text = data.description;
                detailDescriptionText.fontSize = detailBodyFontSize;
                detailDescriptionText.enableAutoSizing = true;
                detailDescriptionText.fontSizeMin = 18f;
                detailDescriptionText.fontSizeMax = detailBodyFontSize;
            }
            if (creditText != null) creditText.text = data.imageCredit;

            // Configure detail panel readability
            ConfigureDetailPanel();

            // Hide elements initially
            if (detailPanel != null) detailPanel.SetActive(false);
            if (interactionHighlight != null) interactionHighlight.SetActive(false);
            if (visitedIndicator != null) visitedIndicator.SetActive(data.hasBeenVisited);
            if (voiceoverIndicator != null) voiceoverIndicator.SetActive(false);
            if (videoPlayIcon != null) videoPlayIcon.SetActive(false);
            if (videoPauseIcon != null) videoPauseIcon.SetActive(false);

            // Route media loading based on type
            string mediaType = string.IsNullOrEmpty(data.mediaType) ? MEDIA_PHOTO : data.mediaType.ToLower();

            switch (mediaType)
            {
                case MEDIA_VIDEO:
                    // Load video if file exists, else fallback to poster image
                    if (!string.IsNullOrEmpty(data.videoPath) && System.IO.File.Exists(System.IO.Path.Combine(Application.streamingAssetsPath, "EventContent", data.videoPath)))
                    {
                        SetupVideoPlayer(data);
                    }
                    else if (!string.IsNullOrEmpty(data.imagePath))
                    {
                        // Fallback: no video file found, show image
                        if (!string.IsNullOrEmpty(data.videoPath))
                        {
                            Debug.LogWarning($"[EventDisplay] Event '{data.eventId}' requested video '{data.videoPath}' but file doesn't exist. Falling back to poster image.");
                        }
                        StartCoroutine(LoadEventImage(data.imagePath));
                    }
                    break;

                case MEDIA_PHOTO:
                case MEDIA_ILLUSTRATION:
                default:
                    if (!string.IsNullOrEmpty(data.imagePath))
                    {
                        StartCoroutine(LoadEventImage(data.imagePath));
                    }
                    break;
            }

            // Load voiceover (prioritize voiceoverPath, then narrationAudioPath)
            string audioPath = !string.IsNullOrEmpty(data.voiceoverPath)
                ? Path.Combine("voiceovers", data.voiceoverPath)
                : data.narrationAudioPath;

            if (!string.IsNullOrEmpty(audioPath))
            {
                AudioSource targetSource = voiceoverAudioSource != null ? voiceoverAudioSource : narrationAudioSource;
                if (targetSource != null)
                {
                    StartCoroutine(LoadAudio(audioPath, targetSource));
                }
            }

            // Cache player head reference for proximity checks
            _playerHead = Camera.main?.transform;

            // Subscribe to AudioFocus
            OnMediaStarted += HandleGlobalMediaStarted;

            // Animate reveal
            StartCoroutine(AnimateReveal());
        }

        private void HandleGlobalMediaStarted(EventDisplay sender)
        {
            if (sender == this) return;

            // Mute or pause if another exhibit takes focus and is far enough away
            if (Vector3.Distance(transform.position, sender.transform.position) > 2.0f)
            {
                if (_isVideoPlaying) PauseVideo();
                if (GetActiveAudioSource() != null && GetActiveAudioSource().isPlaying)
                {
                    StopVoiceover();
                }
            }
        }

        /// <summary>
        /// Configure the detail panel for optimal VR readability.
        /// </summary>
        private void ConfigureDetailPanel()
        {
            if (detailPanelBackground != null)
            {
                detailPanelBackground.color = detailBackgroundColor;
            }

            if (detailDescriptionText != null)
            {
                detailDescriptionText.fontSize = detailBodyFontSize;
                detailDescriptionText.color = new Color(0.95f, 0.95f, 0.95f, 1f);
                detailDescriptionText.lineSpacing = 8f;
                // Enable overflow scrolling for long descriptions
                detailDescriptionText.overflowMode = TMPro.TextOverflowModes.ScrollRect;
            }

            if (titleText != null && detailPanel != null)
            {
                // Title in detail panel gets larger font
                var detailTitle = detailPanel.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                if (detailTitle != null)
                {
                    detailTitle.fontSize = detailTitleFontSize;
                }
            }
        }

        private void Update()
        {
            // Proximity-based video autoplay
            if (_videoReady && _eventData != null && _eventData.videoAutoplay && !_proximityAutoplayTriggered)
            {
                if (_playerHead == null) _playerHead = Camera.main?.transform;

                if (_playerHead != null)
                {
                    float distance = Vector3.Distance(_playerHead.position, transform.position);
                    if (distance <= autoplayProximity)
                    {
                        _proximityAutoplayTriggered = true;
                        PlayVideo();
                    }
                }
            }

            // Pause video when player walks away
            if (_isVideoPlaying && _playerHead != null)
            {
                float distance = Vector3.Distance(_playerHead.position, transform.position);
                if (distance > autoplayProximity * 2f)
                {
                    PauseVideo();
                    _proximityAutoplayTriggered = false; // Allow re-trigger on return
                }
            }

            // Update voiceover indicator
            UpdateVoiceoverIndicator();
        }

        /// <summary>
        /// Called when the player looks at or points at this event frame.
        /// </summary>
        public void OnGazeEnter()
        {
            if (interactionHighlight != null)
                interactionHighlight.SetActive(true);
        }

        /// <summary>
        /// Called when the player looks away from this event frame.
        /// </summary>
        public void OnGazeExit()
        {
            if (interactionHighlight != null)
                interactionHighlight.SetActive(false);
        }

        /// <summary>
        /// Called when the player selects this event (trigger press, hand pinch, etc.)
        /// Toggles the detail panel. For video events, toggles play/pause.
        /// </summary>
        public void OnSelect()
        {
            string mediaType = _eventData != null ? (_eventData.mediaType ?? MEDIA_PHOTO).ToLower() : MEDIA_PHOTO;

            if (mediaType == MEDIA_VIDEO && _videoReady && !_isDetailOpen)
            {
                // First select on video: toggle play/pause
                if (_isVideoPlaying)
                    PauseVideo();
                else
                    PlayVideo();
                return;
            }

            // Toggle detail panel
            _isDetailOpen = !_isDetailOpen;

            if (detailPanel != null)
            {
                if (_deployCoroutine != null) StopCoroutine(_deployCoroutine);
                _deployCoroutine = StartCoroutine(AnimatePanelDeploy(_isDetailOpen));
            }

            if (_isDetailOpen)
            {
                // Report as viewed
                GalleryManager.Instance?.ReportEventViewed(_eventData);
                if (visitedIndicator != null) visitedIndicator.SetActive(true);

                // Auto-play voiceover
                StartVoiceover();

                Debug.Log($"[EventDisplay] Opened details: {_eventData.title}");
            }
            else
            {
                // Stop voiceover
                StopVoiceover();

                // For video events, pause video when closing detail
                if (mediaType == MEDIA_VIDEO && _isVideoPlaying)
                {
                    PauseVideo();
                }
                
                // Release audio focus
                OnMediaStopped?.Invoke(this);
            }
        }

        #region UI Animation
        
        private Coroutine _deployCoroutine;
        private IEnumerator AnimatePanelDeploy(bool open)
        {
            if (open) detailPanel.SetActive(true);
            
            Vector3 startScale = detailPanel.transform.localScale;
            Vector3 endScale = open ? Vector3.one : new Vector3(0.01f, 0.01f, 0.01f);
            float duration = 0.3f;
            float elaps = 0;

            // Optional: gently pulse the main picture
            Vector3 baseImgScale = imageRenderer != null ? imageRenderer.transform.localScale : Vector3.one;
            Vector3 targetImgScale = open ? baseImgScale * 1.05f : baseImgScale / 1.05f;

            while (elaps < duration)
            {
                elaps += Time.deltaTime;
                float t = Mathf.SmoothStep(0, 1, elaps / duration);
                detailPanel.transform.localScale = Vector3.Lerp(startScale, endScale, t);
                
                if (imageRenderer != null)
                    imageRenderer.transform.localScale = Vector3.Lerp(imageRenderer.transform.localScale, targetImgScale, Time.deltaTime * 5f);
                    
                yield return null;
            }

            detailPanel.transform.localScale = endScale;
            if (!open) detailPanel.SetActive(false);
        }

        #endregion

        #region Video Playback

        /// <summary>
        /// Set up the VideoPlayer component for video-type events.
        /// </summary>
        private void SetupVideoPlayer(EventData data)
        {
            // Create VideoPlayer if not assigned
            if (videoPlayer == null)
            {
                videoPlayer = gameObject.AddComponent<VideoPlayer>();
            }

            // Create RenderTexture
            _videoRenderTexture = new RenderTexture(videoRenderTextureWidth, videoRenderTextureHeight, 0);
            _videoRenderTexture.Create();

            // Configure VideoPlayer
            string fullPath = Path.Combine(Application.streamingAssetsPath, "EventContent", data.videoPath);
            videoPlayer.source = VideoSource.Url;
            videoPlayer.url = fullPath.Contains("://") ? fullPath : "file:///" + fullPath;
            videoPlayer.targetTexture = _videoRenderTexture;
            videoPlayer.isLooping = data.videoLoop;
            videoPlayer.playOnAwake = false;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;

            // Audio output through the narration source or a dedicated one
            videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            AudioSource videoAudio = narrationAudioSource != null ? narrationAudioSource : GetComponent<AudioSource>();
            if (videoAudio == null) videoAudio = gameObject.AddComponent<AudioSource>();
            videoPlayer.SetTargetAudioSource(0, videoAudio);

            // Apply render texture to the frame material
            if (imageMaterialTemplate != null)
            {
                _imageMaterial = new Material(imageMaterialTemplate);
            }
            else
            {
                _imageMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            }
            _imageMaterial.mainTexture = _videoRenderTexture;

            if (imageRenderer != null)
            {
                imageRenderer.material = _imageMaterial;

                        float aspect = (float)videoRenderTextureWidth / videoRenderTextureHeight;
                        float scaleX, scaleY;
                        
                        if (aspect > imageWidth / imageHeight)
                        {
                            // Video is wider than frame ratio
                            scaleX = imageWidth;
                            scaleY = imageWidth / aspect;
                        }
                        else
                        {
                            // Video is taller than frame ratio
                            scaleY = imageHeight;
                            scaleX = imageHeight * aspect;
                        }

                        imageRenderer.transform.localScale = new Vector3(scaleX, scaleY, 1f);
            }

            // Prepare video
            videoPlayer.prepareCompleted += OnVideoPrepared;
            videoPlayer.Prepare();

            // Also load the static image as a poster frame
            if (!string.IsNullOrEmpty(data.imagePath))
            {
                StartCoroutine(LoadEventImage(data.imagePath));
            }

            if (videoPlayIcon != null) videoPlayIcon.SetActive(true);

            Debug.Log($"[EventDisplay] Video setup for: {data.eventId} → {data.videoPath}");
        }

        private void OnVideoPrepared(VideoPlayer source)
        {
            _videoReady = true;
            Debug.Log($"[EventDisplay] Video prepared: {_eventData?.eventId}");
        }

        private void PlayVideo()
        {
            if (videoPlayer == null || !_videoReady) return;

            videoPlayer.Play();
            _isVideoPlaying = true;
            OnMediaStarted?.Invoke(this);

            if (videoPlayIcon != null) videoPlayIcon.SetActive(false);
            if (videoPauseIcon != null) videoPauseIcon.SetActive(true);

            // Switch material to render texture
            if (_imageMaterial != null)
            {
                _imageMaterial.mainTexture = _videoRenderTexture;
            }
        }

        private void PauseVideo()
        {
            if (videoPlayer == null) return;

            videoPlayer.Pause();
            _isVideoPlaying = false;
            OnMediaStopped?.Invoke(this);

            if (videoPlayIcon != null) videoPlayIcon.SetActive(true);
            if (videoPauseIcon != null) videoPauseIcon.SetActive(false);
        }

        #endregion

        #region Voiceover / Narration

        /// <summary>
        /// Start voiceover playback. Prefers voiceoverAudioSource, falls back to narrationAudioSource.
        /// </summary>
        private void StartVoiceover()
        {
            AudioSource source = GetActiveAudioSource();
            if (source != null && source.clip != null)
            {
                source.Play();
                OnMediaStarted?.Invoke(this);
                if (voiceoverIndicator != null) voiceoverIndicator.SetActive(true);
                if (voiceoverStatusText != null) voiceoverStatusText.text = "🔊 Reproduciendo...";
            }
        }

        /// <summary>
        /// Stop voiceover playback.
        /// </summary>
        public void StopVoiceover()
        {
            AudioSource source = GetActiveAudioSource();
            if (source != null && source.isPlaying)
            {
                source.Stop();
                OnMediaStopped?.Invoke(this);
            }
            if (voiceoverIndicator != null) voiceoverIndicator.SetActive(false);
        }

        public void ToggleVoiceover()
        {
            AudioSource source = GetActiveAudioSource();
            if (source == null) return;

            if (source.isPlaying)
                source.Pause();
            else
                source.Play();
        }

        public void RestartVoiceover()
        {
            AudioSource source = GetActiveAudioSource();
            if (source == null) return;

            source.Stop();
            source.Play();
        }

        /// <summary>
        /// Update the voiceover indicator icon based on playback state.
        /// </summary>
        private void UpdateVoiceoverIndicator()
        {
            AudioSource source = GetActiveAudioSource();
            if (source == null) return;

            bool isPlaying = source.isPlaying;

            if (voiceoverIndicator != null && voiceoverIndicator.activeSelf != isPlaying && _isDetailOpen)
            {
                voiceoverIndicator.SetActive(isPlaying);
            }

            if (!isPlaying && voiceoverStatusText != null && _isDetailOpen)
            {
                voiceoverStatusText.text = "";
            }
        }

        /// <summary>
        /// Get the active audio source — prefers voiceover, falls back to narration.
        /// </summary>
        private AudioSource GetActiveAudioSource()
        {
            if (voiceoverAudioSource != null && voiceoverAudioSource.clip != null)
                return voiceoverAudioSource;
            if (narrationAudioSource != null && narrationAudioSource.clip != null)
                return narrationAudioSource;
            return null;
        }

        #endregion

        #region Image Loading

        /// <summary>
        /// Load an image from StreamingAssets and apply it to the frame renderer.
        /// Works on both desktop (file path) and Android/Quest (UnityWebRequest).
        /// </summary>
        private IEnumerator LoadEventImage(string relativePath)
        {
            string fullPath = Path.Combine(Application.streamingAssetsPath, "EventContent", relativePath);

            // Use UnityWebRequest for cross-platform compatibility (required on Android/Quest)
            string uri = fullPath.Contains("://") ? fullPath : "file:///" + fullPath;

            using var request = UnityWebRequestTexture.GetTexture(uri);
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                _loadedTexture = DownloadHandlerTexture.GetContent(request);

                // Only set material if not already set by video (video uses RenderTexture)
                string mediaType = _eventData != null ? (_eventData.mediaType ?? MEDIA_PHOTO).ToLower() : MEDIA_PHOTO;
                bool isVideoWithRenderTex = mediaType == MEDIA_VIDEO && _videoRenderTexture != null;

                if (!isVideoWithRenderTex)
                {
                    if (imageMaterialTemplate != null)
                    {
                        _imageMaterial = new Material(imageMaterialTemplate);
                    }
                    else
                    {
                        _imageMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    }

                    _imageMaterial.mainTexture = _loadedTexture;

                    if (imageRenderer != null)
                    {
                        imageRenderer.material = _imageMaterial;

                        // Adjust UV/scale based on image aspect ratio
                        float aspect = (float)_loadedTexture.width / _loadedTexture.height;
                        float scaleX, scaleY;

                        if (aspect > imageWidth / imageHeight)
                        {
                            // Image is wider than frame ratio
                            scaleX = imageWidth;
                            scaleY = imageWidth / aspect;
                        }
                        else
                        {
                            // Image is taller than frame ratio
                            scaleY = imageHeight;
                            scaleX = imageHeight * aspect;
                        }

                        imageRenderer.transform.localScale = new Vector3(scaleX, scaleY, 1f);
                    }
                }
            }
            else
            {
                Debug.LogWarning($"[EventDisplay] Failed to load image: {fullPath} — {request.error}");
            }
        }

        #endregion

        #region Audio Loading

        /// <summary>
        /// Load an audio clip from StreamingAssets and assign it to the given AudioSource.
        /// </summary>
        private IEnumerator LoadAudio(string relativePath, AudioSource targetSource)
        {
            string fullPath = Path.Combine(Application.streamingAssetsPath, "EventContent", relativePath);
            string uri = fullPath.Contains("://") ? fullPath : "file:///" + fullPath;

            using var request = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.OGGVORBIS);
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                var clip = DownloadHandlerAudioClip.GetContent(request);
                targetSource.clip = clip;
                targetSource.spatialBlend = 1f; // 3D spatial audio
                targetSource.minDistance = 1f;
                targetSource.maxDistance = 5f;
            }
            else
            {
                Debug.LogWarning($"[EventDisplay] Failed to load audio: {fullPath}");
            }
        }

        #endregion

        /// <summary>
        /// Smooth scale-up animation when the frame appears.
        /// </summary>
        private IEnumerator AnimateReveal()
        {
            transform.localScale = Vector3.zero;
            yield return new WaitForSeconds(revealDelay);

            float duration = 0.4f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = revealCurve.Evaluate(elapsed / duration);
                transform.localScale = Vector3.one * t;
                yield return null;
            }

            transform.localScale = Vector3.one;
        }

        private void OnDestroy()
        {
            OnMediaStarted -= HandleGlobalMediaStarted;
            // Clean up dynamically created resources
            if (_imageMaterial != null) Destroy(_imageMaterial);
            if (_loadedTexture != null) Destroy(_loadedTexture);
            if (_videoRenderTexture != null)
            {
                _videoRenderTexture.Release();
                Destroy(_videoRenderTexture);
            }
        }
    }
}
