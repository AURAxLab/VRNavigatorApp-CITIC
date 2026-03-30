/*
 * -----------------------------------------------------------------------------
 * Project: VR Navigator - CITIC/ECCI
 * Author: Alexander Barquero Elizondo, Ph.D.
 * Laboratory: AURAxLab
 * Institution: CITIC/ECCI, Universidad de Costa Rica
 * License: MIT
 * -----------------------------------------------------------------------------
 */

using System;
using System.Collections;
using System.IO;
using UnityEngine;
using VRNavigator.Data;

namespace VRNavigator.Core
{
    /// <summary>
    /// Central manager for the gallery experience.
    /// Handles manifest loading, hall transitions, and global state.
    /// This is the entry point — attach to a persistent GameObject in the scene.
    /// </summary>
    public class GalleryManager : MonoBehaviour
    {
        public static GalleryManager Instance { get; private set; }

        [Header("Configuration")]
        [Tooltip("ScriptableObject manifest (used if no JSON override exists)")]
        [SerializeField] private GalleryManifest fallbackManifest;

        [Tooltip("Path to JSON manifest relative to StreamingAssets")]
        [SerializeField] private string jsonManifestPath = "EventContent/gallery_manifest.json";

        [Tooltip("Enable if the scene was pre-built by the SceneGenerator editor tool.\nWhen true, the manager loads data but does NOT destroy/rebuild the scene.")]
        [SerializeField] private bool usePrebuiltScene = true;

        [Header("Runtime References")]
        [SerializeField] private Transform hallContainer;
        [SerializeField] private Transform playerRig;
        [SerializeField] private GameObject loadingScreen;

        [Header("Prefabs (only needed if usePrebuiltScene is OFF)")]
        [SerializeField] private GameObject eventFramePrefab;
        [SerializeField] private GameObject hallDoorPrefab;
        [SerializeField] private GameObject hallSignPrefab;

        // Runtime state
        public GalleryManifest Manifest { get; private set; }
        public HallData CurrentHall { get; private set; }
        public int TotalEventsVisited { get; private set; }

        // Events
        public event Action<HallData> OnHallEntered;
        public event Action<EventData> OnEventViewed;
        public event Action OnGalleryLoaded;
        public event Action OnGalleryReset;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }
        }

        private IEnumerator Start()
        {
            ShowLoading(true);

            // Try loading JSON manifest first (data-driven pipeline)
            yield return StartCoroutine(LoadManifest());

            if (Manifest == null)
            {
                Debug.LogError("[GalleryManager] No manifest loaded. Cannot start gallery.");
                yield break;
            }

            Debug.Log($"[GalleryManager] Loaded gallery: {Manifest.galleryTitle}");
            Debug.Log($"[GalleryManager] Halls: {Manifest.halls.Count}, Events: {Manifest.events.Count}");

            if (usePrebuiltScene)
            {
                // Scene was pre-built by SceneGenerator — just register the first hall
                // without destroying or rebuilding anything.
                var entryHall = Manifest.GetEntryHall();
                if (entryHall != null)
                {
                    CurrentHall = entryHall;
                    OnHallEntered?.Invoke(entryHall);
                    Debug.Log($"[GalleryManager] Pre-built scene mode. Starting in hall: {entryHall.displayName}");
                }

                // Find all pre-built frames and attach EventDisplay + data
                yield return StartCoroutine(InitializePrebuiltFrames());
            }
            else
            {
                // Dynamic mode — build halls at runtime from prefabs
                var entryHall = Manifest.GetEntryHall();
                if (entryHall != null)
                {
                    yield return StartCoroutine(TransitionToHall(entryHall.hallId, false));
                }
            }

            ShowLoading(false);
            OnGalleryLoaded?.Invoke();
        }

        /// <summary>
        /// In pre-built scene mode, find all frame GameObjects and attach
        /// EventDisplay components so images/text load at runtime.
        /// Frames are expected to be named "EventFrame_{eventId}" or "Frame_{eventId}".
        /// </summary>
        private IEnumerator InitializePrebuiltFrames()
        {
            int initialized = 0;
            int notFound = 0;

            foreach (var evt in Manifest.events)
            {
                // Try both naming conventions from SceneGenerator
                string[] possibleNames = {
                    $"EventFrame_{evt.eventId}",
                    $"Frame_{evt.eventId}"
                };

                GameObject frameObj = null;
                foreach (var name in possibleNames)
                {
                    frameObj = GameObject.Find(name);
                    if (frameObj != null) break;
                }

                if (frameObj == null)
                {
                    Debug.LogWarning($"[GalleryManager] Pre-built frame not found for event: {evt.eventId}");
                    notFound++;
                    continue;
                }

                // Add EventDisplay if not already present
                var display = frameObj.GetComponent<EventDisplay>();
                if (display == null)
                {
                    display = frameObj.AddComponent<EventDisplay>();
                }

                display.Initialize(evt);
                initialized++;

                // Yield every few frames to avoid hitches
                if (initialized % 5 == 0)
                    yield return null;
            }

            Debug.Log($"[GalleryManager] Initialized {initialized} pre-built frames. ({notFound} not found in scene)");
        }

        /// <summary>
        /// Load the gallery manifest from JSON or fallback to ScriptableObject.
        /// </summary>
        private IEnumerator LoadManifest()
        {
            string fullPath = Path.Combine(Application.streamingAssetsPath, jsonManifestPath);

            // On Android/Quest, use UnityWebRequest for StreamingAssets
            if (fullPath.Contains("://") || fullPath.Contains("jar:"))
            {
                using var request = UnityEngine.Networking.UnityWebRequest.Get(fullPath);
                yield return request.SendWebRequest();

                if (request.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                {
                    Manifest = GalleryManifest.CreateFromJson(request.downloadHandler.text);
                    Debug.Log("[GalleryManager] Loaded manifest from StreamingAssets (Android)");
                    yield break;
                }
            }
            else if (File.Exists(fullPath))
            {
                string json = File.ReadAllText(fullPath);
                Manifest = GalleryManifest.CreateFromJson(json);
                Debug.Log("[GalleryManager] Loaded manifest from StreamingAssets (Desktop)");
                yield break;
            }

            // Fallback to ScriptableObject
            if (fallbackManifest != null)
            {
                Manifest = fallbackManifest;
                Debug.Log("[GalleryManager] Using fallback ScriptableObject manifest");
            }
        }

        /// <summary>
        /// Transition the player to a different hall.
        /// Handles loading screen, hall instantiation, and player teleport.
        /// </summary>
        public IEnumerator TransitionToHall(string hallId, bool showTransition = true)
        {
            var hallData = Manifest.halls.Find(h => h.hallId == hallId);
            if (hallData == null)
            {
                Debug.LogError($"[GalleryManager] Hall not found: {hallId}");
                yield break;
            }

            if (showTransition)
            {
                ShowLoading(true);
                yield return new WaitForSeconds(0.5f); // Brief fade
            }

            // Clear previous hall contents (only in dynamic mode)
            if (!usePrebuiltScene && hallContainer != null)
            {
                foreach (Transform child in hallContainer)
                {
                    Destroy(child.gameObject);
                }
            }

            // Build the new hall
            CurrentHall = hallData;
            yield return StartCoroutine(BuildHall(hallData));

            // Position player at hall entrance
            if (playerRig != null)
            {
                playerRig.position = new Vector3(0f, 0f, 1f); // Near entrance
                playerRig.rotation = Quaternion.identity;
            }

            if (showTransition)
            {
                yield return new WaitForSeconds(0.3f);
                ShowLoading(false);
            }

            OnHallEntered?.Invoke(hallData);
            Debug.Log($"[GalleryManager] Entered hall: {hallData.displayName}");
        }

        /// <summary>
        /// Builds a hall's contents: walls with event frames, doors, signage.
        /// This is the procedural scene builder that reads from the manifest.
        /// </summary>
        private IEnumerator BuildHall(HallData hall)
        {
            var events = Manifest.GetEventsForHall(hall.hallId);
            Debug.Log($"[GalleryManager] Building hall '{hall.displayName}' with {events.Count} events");

            // Build event frames along walls
            foreach (var evt in events)
            {
                Vector3 position = CalculateFramePosition(hall, evt.wallSide, evt.positionIndex);
                Quaternion rotation = CalculateFrameRotation(evt.wallSide);

                if (eventFramePrefab != null)
                {
                    var frameObj = Instantiate(eventFramePrefab, position, rotation, hallContainer);
                    frameObj.name = $"EventFrame_{evt.eventId}";

                    var display = frameObj.GetComponent<EventDisplay>();
                    if (display != null)
                    {
                        display.Initialize(evt);
                    }
                }

                // Yield periodically to avoid frame hitches
                if (events.IndexOf(evt) % 3 == 0)
                    yield return null;
            }

            // Add hall entrance sign
            if (hallSignPrefab != null)
            {
                var sign = Instantiate(hallSignPrefab, new Vector3(0f, 2.8f, 0.1f), Quaternion.identity, hallContainer);
                var signText = sign.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                if (signText != null)
                {
                    signText.text = hall.displayName;
                }
            }

            // Add door to next hall
            if (!string.IsNullOrEmpty(hall.nextHallId) && hallDoorPrefab != null)
            {
                Vector3 doorPos = new Vector3(0f, 0f, hall.roomDimensions.z) + hall.exitPortalOffset;
                var door = Instantiate(hallDoorPrefab, doorPos, Quaternion.identity, hallContainer);
                var doorTrigger = door.GetComponent<HallDoorTrigger>();
                if (doorTrigger != null)
                {
                    doorTrigger.Initialize(hall.nextHallId);
                }
            }

            // Add door to previous hall
            if (!string.IsNullOrEmpty(hall.previousHallId) && hallDoorPrefab != null)
            {
                Vector3 doorPos = new Vector3(0f, 0f, -0.5f);
                var door = Instantiate(hallDoorPrefab, doorPos, Quaternion.LookRotation(Vector3.back), hallContainer);
                var doorTrigger = door.GetComponent<HallDoorTrigger>();
                if (doorTrigger != null)
                {
                    doorTrigger.Initialize(hall.previousHallId);
                }
            }
        }

        /// <summary>
        /// Calculate world position for a frame based on wall side and index.
        /// </summary>
        private Vector3 CalculateFramePosition(HallData hall, int wallSide, int positionIndex)
        {
            float halfWidth = hall.roomDimensions.x / 2f;
            float startZ = 2f; // Offset from entrance
            float spacing = hall.frameSpacing;
            float height = hall.frameHeight;

            return wallSide switch
            {
                0 => new Vector3(-halfWidth + 0.05f, height, startZ + positionIndex * spacing), // Left wall
                1 => new Vector3(halfWidth - 0.05f, height, startZ + positionIndex * spacing),  // Right wall
                2 => new Vector3(0f, height, hall.roomDimensions.z - 0.5f),                     // End wall (featured)
                _ => Vector3.zero
            };
        }

        /// <summary>
        /// Calculate rotation for a frame based on which wall it's on.
        /// </summary>
        private Quaternion CalculateFrameRotation(int wallSide)
        {
            return wallSide switch
            {
                0 => Quaternion.Euler(0f, 90f, 0f),   // Left wall: face right
                1 => Quaternion.Euler(0f, -90f, 0f),  // Right wall: face left
                2 => Quaternion.Euler(0f, 180f, 0f),  // End wall: face back toward entrance
                _ => Quaternion.identity
            };
        }

        /// <summary>
        /// Called by EventDisplay when the user views an event.
        /// </summary>
        public void ReportEventViewed(EventData data)
        {
            if (!data.hasBeenVisited)
            {
                data.hasBeenVisited = true;
                TotalEventsVisited++;
            }
            OnEventViewed?.Invoke(data);
        }

        /// <summary>
        /// Navigate to the next hall from the current one.
        /// </summary>
        public void GoToNextHall()
        {
            if (CurrentHall != null && !string.IsNullOrEmpty(CurrentHall.nextHallId))
            {
                StartCoroutine(TransitionToHall(CurrentHall.nextHallId));
            }
        }

        /// <summary>
        /// Navigate to the previous hall.
        /// </summary>
        public void GoToPreviousHall()
        {
            if (CurrentHall != null && !string.IsNullOrEmpty(CurrentHall.previousHallId))
            {
                StartCoroutine(TransitionToHall(CurrentHall.previousHallId));
            }
        }

        /// <summary>
        /// Navigate directly to a specific hall by ID.
        /// Used by the main menu for direct hall access.
        /// </summary>
        public void GoToHall(string hallId)
        {
            if (Manifest != null && Manifest.halls.Exists(h => h.hallId == hallId))
            {
                StartCoroutine(TransitionToHall(hallId));
            }
        }

        /// <summary>
        /// Restart the entire gallery. Resets visited state and returns to the first hall.
        /// Called from Settings panel or main menu.
        /// </summary>
        public void RestartGallery()
        {
            // Reset all visited states
            if (Manifest != null)
            {
                foreach (var evt in Manifest.events)
                {
                    evt.hasBeenVisited = false;
                }
            }
            TotalEventsVisited = 0;

            // Go back to the first hall
            var entryHall = Manifest?.GetEntryHall();
            if (entryHall != null)
            {
                StartCoroutine(TransitionToHall(entryHall.hallId));
            }

            OnGalleryReset?.Invoke();
            Debug.Log("[GalleryManager] Gallery restarted.");
        }

        private void ShowLoading(bool show)
        {
            if (loadingScreen != null)
                loadingScreen.SetActive(show);
        }
    }
}
