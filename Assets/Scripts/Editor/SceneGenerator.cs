/*
 * -----------------------------------------------------------------------------
 * Project: VR Navigator - CITIC/ECCI
 * Author: Alexander Barquero Elizondo, Ph.D.
 * Laboratory: AURAxLab
 * Institution: CITIC/ECCI, Universidad de Costa Rica
 * License: MIT
 * -----------------------------------------------------------------------------
 */

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRNavigator.Data;

namespace VRNavigator.Editor
{
    /// <summary>
    /// Editor tool that procedurally generates gallery scenes from a JSON manifest.
    /// This is the core automation pipeline — it reads your manifest and builds
    /// Unity scenes with properly placed event frames, doors, lighting, and navigation.
    ///
    /// Usage: Unity Menu → VR Navigator → Generate Gallery Scenes
    /// </summary>
    public class SceneGenerator : EditorWindow
    {
        private string _manifestPath = "Assets/StreamingAssets/EventContent/gallery_manifest.json";
        private string _outputSceneFolder = "Assets/Scenes";
        private bool _generateCombinedScene = true;
        private bool _generatePerHallScenes = false;
        private bool _addProBuilderRooms = true;
        private bool _addBasicLighting = true;
        private Vector2 _scrollPos;

        // Prefab references
        private GameObject _eventFramePrefab;
        private GameObject _hallDoorPrefab;
        private GameObject _hallSignPrefab;
        private Material _wallMaterial;
        private Material _floorMaterial;
        private Material _ceilingMaterial;

        [MenuItem("VR Navigator/Generate Gallery Scenes", false, 10)]
        public static void ShowWindow()
        {
            GetWindow<SceneGenerator>("Gallery Scene Generator");
        }

        [MenuItem("VR Navigator/Quick Generate (Default Settings)", false, 11)]
        public static void QuickGenerate()
        {
            var generator = CreateInstance<SceneGenerator>();
            generator.RunGeneration();
        }

        private void OnGUI()
        {
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            GUILayout.Label("VR Navigator — Gallery Scene Generator", EditorStyles.boldLabel);
            EditorGUILayout.Space(10);

            EditorGUILayout.LabelField("Data Source", EditorStyles.miniBoldLabel);
            _manifestPath = EditorGUILayout.TextField("Manifest JSON Path", _manifestPath);

            if (GUILayout.Button("Browse...", GUILayout.Width(80)))
            {
                string path = EditorUtility.OpenFilePanel("Select Gallery Manifest", "Assets/StreamingAssets", "json");
                if (!string.IsNullOrEmpty(path))
                {
                    _manifestPath = "Assets" + path.Substring(Application.dataPath.Length);
                }
            }

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Output", EditorStyles.miniBoldLabel);
            _outputSceneFolder = EditorGUILayout.TextField("Scene Output Folder", _outputSceneFolder);
            _generateCombinedScene = EditorGUILayout.Toggle("Combined Scene (All Halls)", _generateCombinedScene);
            _generatePerHallScenes = EditorGUILayout.Toggle("Per-Hall Scenes", _generatePerHallScenes);

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Room Generation", EditorStyles.miniBoldLabel);
            _addProBuilderRooms = EditorGUILayout.Toggle("Generate Primitive Rooms", _addProBuilderRooms);
            _addBasicLighting = EditorGUILayout.Toggle("Add Basic Lighting", _addBasicLighting);

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Prefab References (Optional)", EditorStyles.miniBoldLabel);
            _eventFramePrefab = (GameObject)EditorGUILayout.ObjectField("Event Frame Prefab", _eventFramePrefab, typeof(GameObject), false);
            _hallDoorPrefab = (GameObject)EditorGUILayout.ObjectField("Hall Door Prefab", _hallDoorPrefab, typeof(GameObject), false);
            _hallSignPrefab = (GameObject)EditorGUILayout.ObjectField("Hall Sign Prefab", _hallSignPrefab, typeof(GameObject), false);
            _wallMaterial = (Material)EditorGUILayout.ObjectField("Wall Material", _wallMaterial, typeof(Material), false);
            _floorMaterial = (Material)EditorGUILayout.ObjectField("Floor Material", _floorMaterial, typeof(Material), false);
            _ceilingMaterial = (Material)EditorGUILayout.ObjectField("Ceiling Material", _ceilingMaterial, typeof(Material), false);

            EditorGUILayout.Space(20);

            EditorGUI.BeginDisabledGroup(string.IsNullOrEmpty(_manifestPath));
            if (GUILayout.Button("🏛️  Generate Gallery", GUILayout.Height(40)))
            {
                RunGeneration();
            }
            EditorGUI.EndDisabledGroup();

            EditorGUILayout.Space(10);
            if (GUILayout.Button("Validate Manifest", GUILayout.Height(25)))
            {
                ValidateManifest();
            }

            EditorGUILayout.EndScrollView();
        }

        private void RunGeneration()
        {
            // Load manifest
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), _manifestPath);
            if (!File.Exists(fullPath))
            {
                EditorUtility.DisplayDialog("Error", $"Manifest not found at:\n{fullPath}", "OK");
                return;
            }

            string json = File.ReadAllText(fullPath);
            var manifest = ScriptableObject.CreateInstance<GalleryManifest>();
            JsonUtility.FromJsonOverwrite(json, manifest);

            Debug.Log($"[SceneGenerator] Loaded manifest: {manifest.galleryTitle}");
            Debug.Log($"[SceneGenerator] Halls: {manifest.halls.Count}, Events: {manifest.events.Count}");

            // Ensure output folder exists
            if (!AssetDatabase.IsValidFolder(_outputSceneFolder))
            {
                string[] parts = _outputSceneFolder.Split('/');
                string current = parts[0];
                for (int i = 1; i < parts.Length; i++)
                {
                    string next = current + "/" + parts[i];
                    if (!AssetDatabase.IsValidFolder(next))
                        AssetDatabase.CreateFolder(current, parts[i]);
                    current = next;
                }
            }

            if (_generateCombinedScene)
            {
                GenerateCombinedScene(manifest);
            }

            if (_generatePerHallScenes)
            {
                foreach (var hall in manifest.halls)
                {
                    GenerateHallScene(manifest, hall);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("Success",
                $"Gallery scenes generated!\nHalls: {manifest.halls.Count}\nEvents: {manifest.events.Count}",
                "OK");
        }

        /// <summary>
        /// Generate a single scene containing all halls laid out sequentially.
        /// </summary>
        private void GenerateCombinedScene(GalleryManifest manifest)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Gallery_Main";

            // Create root containers
            var galleryRoot = new GameObject("Gallery");
            var managersRoot = new GameObject("Managers");

            // Add GalleryManager
            var managerObj = new GameObject("GalleryManager");
            managerObj.transform.SetParent(managersRoot.transform);
            // Note: GalleryManager component can't be added here without the compiled DLL
            // Instead, we add a placeholder tag
            managerObj.tag = "GameController";
            AddCommentComponent(managerObj, "Add GalleryManager component. Set Manifest reference and prefabs.");

            // Add Ambient Audio Manager
            var audioObj = new GameObject("AmbientAudioManager");
            audioObj.transform.SetParent(managersRoot.transform);
            var audioSourceA = audioObj.AddComponent<AudioSource>();
            audioSourceA.playOnAwake = false;
            audioSourceA.loop = true;
            var audioSourceB = new GameObject("AmbientSourceB").AddComponent<AudioSource>();
            audioSourceB.transform.SetParent(audioObj.transform);
            audioSourceB.playOnAwake = false;
            audioSourceB.loop = true;
            AddCommentComponent(audioObj, "Add AmbientAudioManager component. Assign both AudioSource references.");

            // Calculate total hall layout
            float zOffset = 0f;

            foreach (var hall in manifest.halls)
            {
                var hallObj = new GameObject($"Hall_{hall.hallId}");
                hallObj.transform.SetParent(galleryRoot.transform);
                hallObj.transform.position = new Vector3(0f, 0f, zOffset);

                // Build room geometry
                if (_addProBuilderRooms)
                {
                    BuildPrimitiveRoom(hallObj.transform, hall);
                }

                // Place event frames
                var events = manifest.GetEventsForHall(hall.hallId);
                PlaceEventFrames(hallObj.transform, hall, events);

                // Add hall sign
                var sign = CreateHallSign(hall);
                sign.transform.SetParent(hallObj.transform);
                sign.transform.localPosition = new Vector3(0f, 2.8f, 0.2f);

                // Add lighting
                if (_addBasicLighting)
                {
                    AddHallLighting(hallObj.transform, hall);
                }

                // Move offset for next hall
                zOffset += hall.roomDimensions.z + 3f; // 3m gap between halls
            }

            // Add XR Origin placeholder
            var xrOrigin = new GameObject("XR Origin (XR Rig)");
            AddCommentComponent(xrOrigin, "Replace with Meta XR Building Blocks camera rig. Add VRNavigationController component.");
            var mainCam = new GameObject("Main Camera");
            mainCam.AddComponent<Camera>();
            mainCam.AddComponent<AudioListener>();
            mainCam.tag = "MainCamera";
            mainCam.transform.SetParent(xrOrigin.transform);
            mainCam.transform.localPosition = new Vector3(0f, 1.6f, 0f);

            // Add directional light
            var sunLight = new GameObject("Directional Light");
            var light = sunLight.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.97f, 0.91f); // Warm white
            light.intensity = 0.5f;
            light.shadows = LightShadows.Soft;
            sunLight.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Save the scene
            string scenePath = $"{_outputSceneFolder}/Gallery_Main.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[SceneGenerator] Saved combined scene: {scenePath}");
        }

        /// <summary>
        /// Generate a separate scene for a single hall.
        /// </summary>
        private void GenerateHallScene(GalleryManifest manifest, HallData hall)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            scene.name = $"Hall_{hall.hallId}";

            var hallObj = new GameObject($"Hall_{hall.hallId}");

            if (_addProBuilderRooms)
                BuildPrimitiveRoom(hallObj.transform, hall);

            var events = manifest.GetEventsForHall(hall.hallId);
            PlaceEventFrames(hallObj.transform, hall, events);

            if (_addBasicLighting)
                AddHallLighting(hallObj.transform, hall);

            string scenePath = $"{_outputSceneFolder}/Hall_{hall.hallId}.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[SceneGenerator] Saved hall scene: {scenePath}");
        }

        /// <summary>
        /// Build a room from Unity primitives (cubes for walls, floor, ceiling).
        /// </summary>
        private void BuildPrimitiveRoom(Transform parent, HallData hall)
        {
            float w = hall.roomDimensions.x;
            float h = hall.roomDimensions.y;
            float d = hall.roomDimensions.z;

            // Floor
            var floor = CreatePrimitive("Floor", PrimitiveType.Cube, parent,
                new Vector3(0, -0.05f, d / 2f),
                new Vector3(w, 0.1f, d),
                _floorMaterial);

            // Ceiling
            var ceiling = CreatePrimitive("Ceiling", PrimitiveType.Cube, parent,
                new Vector3(0, h + 0.05f, d / 2f),
                new Vector3(w, 0.1f, d),
                _ceilingMaterial);

            // Left wall
            var leftWall = CreatePrimitive("Wall_Left", PrimitiveType.Cube, parent,
                new Vector3(-w / 2f - 0.05f, h / 2f, d / 2f),
                new Vector3(0.1f, h, d),
                _wallMaterial);

            // Right wall
            var rightWall = CreatePrimitive("Wall_Right", PrimitiveType.Cube, parent,
                new Vector3(w / 2f + 0.05f, h / 2f, d / 2f),
                new Vector3(0.1f, h, d),
                _wallMaterial);

            // Back wall (entrance - with archway cutout simulated by two columns)
            var backLeft = CreatePrimitive("Wall_Back_Left", PrimitiveType.Cube, parent,
                new Vector3(-w / 4f - 0.5f, h / 2f, -0.05f),
                new Vector3(w / 2f - 1f, h, 0.1f),
                _wallMaterial);

            var backRight = CreatePrimitive("Wall_Back_Right", PrimitiveType.Cube, parent,
                new Vector3(w / 4f + 0.5f, h / 2f, -0.05f),
                new Vector3(w / 2f - 1f, h, 0.1f),
                _wallMaterial);

            // Archway header
            var archway = CreatePrimitive("Wall_Back_Arch", PrimitiveType.Cube, parent,
                new Vector3(0f, h - 0.3f, -0.05f),
                new Vector3(2f, 0.6f, 0.1f),
                _wallMaterial);

            // End wall (with potential door opening)
            if (string.IsNullOrEmpty(hall.nextHallId))
            {
                // Solid end wall (last hall)
                CreatePrimitive("Wall_End", PrimitiveType.Cube, parent,
                    new Vector3(0, h / 2f, d + 0.05f),
                    new Vector3(w, h, 0.1f),
                    _wallMaterial);
            }
            else
            {
                // End wall with door opening
                var endLeft = CreatePrimitive("Wall_End_Left", PrimitiveType.Cube, parent,
                    new Vector3(-w / 4f - 0.5f, h / 2f, d + 0.05f),
                    new Vector3(w / 2f - 1f, h, 0.1f),
                    _wallMaterial);

                var endRight = CreatePrimitive("Wall_End_Right", PrimitiveType.Cube, parent,
                    new Vector3(w / 4f + 0.5f, h / 2f, d + 0.05f),
                    new Vector3(w / 2f - 1f, h, 0.1f),
                    _wallMaterial);

                var endArch = CreatePrimitive("Wall_End_Arch", PrimitiveType.Cube, parent,
                    new Vector3(0f, h - 0.3f, d + 0.05f),
                    new Vector3(2f, 0.6f, 0.1f),
                    _wallMaterial);

                // Door trigger zone
                var doorTrigger = new GameObject("DoorTrigger_Next");
                doorTrigger.transform.SetParent(parent);
                doorTrigger.transform.localPosition = new Vector3(0f, 1f, d);
                var col = doorTrigger.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(2f, 2.5f, 1f);
                AddCommentComponent(doorTrigger, $"Add HallDoorTrigger component. Target Hall: {hall.nextHallId}");
            }

            // Make all walls static for lightmapping
            SetStaticRecursive(parent.gameObject);
        }

        /// <summary>
        /// Place event frame placeholders along the walls of a hall.
        /// </summary>
        private void PlaceEventFrames(Transform parent, HallData hall, List<EventData> events)
        {
            var framesContainer = new GameObject("EventFrames");
            framesContainer.transform.SetParent(parent);

            foreach (var evt in events)
            {
                Vector3 pos = CalculateFramePosition(hall, evt.wallSide, evt.positionIndex);
                Quaternion rot = CalculateFrameRotation(evt.wallSide);

                GameObject frameObj;

                if (_eventFramePrefab != null)
                {
                    frameObj = (GameObject)PrefabUtility.InstantiatePrefab(_eventFramePrefab, framesContainer.transform);
                    frameObj.transform.localPosition = pos;
                    frameObj.transform.localRotation = rot;
                }
                else
                {
                    // Create a placeholder frame from primitives
                    frameObj = CreateEventFramePlaceholder(evt, pos, rot, framesContainer.transform);
                }

                frameObj.name = $"EventFrame_{evt.eventId}";
                AddCommentComponent(frameObj,
                    $"Event: {evt.title}\nDate: {evt.dateDisplay}\nImage: {evt.imagePath}\n" +
                    $"Add EventDisplay + EventFrameInteractable + XRSimpleInteractable components.");
            }
        }

        /// <summary>
        /// Create a visual placeholder for an event frame using primitives.
        /// Used when no prefab is assigned.
        /// </summary>
        private GameObject CreateEventFramePlaceholder(EventData evt, Vector3 pos, Quaternion rot, Transform parent)
        {
            var frame = new GameObject($"Frame_{evt.eventId}");
            frame.transform.SetParent(parent);
            frame.transform.localPosition = pos;
            frame.transform.localRotation = rot;

            // Frame border (dark wood color)
            var border = CreatePrimitive("Border", PrimitiveType.Cube, frame.transform,
                Vector3.zero, new Vector3(1.4f, 1.1f, 0.05f), null);
            var borderRenderer = border.GetComponent<Renderer>();
            if (borderRenderer != null)
            {
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = new Color(0.25f, 0.15f, 0.08f); // Dark wood
                borderRenderer.sharedMaterial = mat;
            }

            // Image surface (white, will be replaced by loaded texture at runtime)
            var image = CreatePrimitive("ImageSurface", PrimitiveType.Quad, frame.transform,
                new Vector3(0f, 0f, -0.026f), new Vector3(1.2f, 0.9f, 1f), null);
            var imageRenderer = image.GetComponent<Renderer>();
            if (imageRenderer != null)
            {
                var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                mat.color = Color.white;
                imageRenderer.sharedMaterial = mat;
            }

            // Plaque (below frame)
            var plaque = CreatePrimitive("Plaque", PrimitiveType.Cube, frame.transform,
                new Vector3(0f, -0.7f, 0f), new Vector3(0.8f, 0.15f, 0.02f), null);
            var plaqueRenderer = plaque.GetComponent<Renderer>();
            if (plaqueRenderer != null)
            {
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = new Color(0.83f, 0.69f, 0.22f); // Gold
                mat.SetFloat("_Metallic", 0.8f);
                mat.SetFloat("_Smoothness", 0.6f);
                plaqueRenderer.sharedMaterial = mat;
            }

            // Add collider for XR interaction
            var collider = frame.AddComponent<BoxCollider>();
            collider.size = new Vector3(1.4f, 1.3f, 0.2f);
            collider.center = new Vector3(0f, -0.1f, 0f);

            return frame;
        }

        /// <summary>
        /// Create a hall entrance sign placeholder.
        /// </summary>
        private GameObject CreateHallSign(HallData hall)
        {
            var sign = new GameObject($"HallSign_{hall.hallId}");

            var bg = CreatePrimitive("SignBG", PrimitiveType.Cube, sign.transform,
                Vector3.zero, new Vector3(3f, 0.5f, 0.05f), null);
            var bgRenderer = bg.GetComponent<Renderer>();
            if (bgRenderer != null)
            {
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = new Color(0.1f, 0.1f, 0.15f); // Dark
                bgRenderer.sharedMaterial = mat;
            }

            AddCommentComponent(sign,
                $"Hall Sign: {hall.displayName}\nPeriod: {hall.eraPeriod}\n" +
                $"Add TextMeshPro - Text (world space) with the hall name.");

            return sign;
        }

        /// <summary>
        /// Add point lights along the hall ceiling for each event frame position.
        /// </summary>
        private void AddHallLighting(Transform parent, HallData hall)
        {
            var lightsContainer = new GameObject("Lights");
            lightsContainer.transform.SetParent(parent);

            float halfWidth = hall.roomDimensions.x / 2f;
            float h = hall.roomDimensions.y;
            float d = hall.roomDimensions.z;

            // Ceiling track lights (one per frame slot)
            int totalSlots = Mathf.Max(hall.leftWallSlots, hall.rightWallSlots);
            for (int i = 0; i < totalSlots; i++)
            {
                float z = 2f + i * hall.frameSpacing;

                // Spotlight on left wall
                if (i < hall.leftWallSlots)
                {
                    var leftLight = new GameObject($"SpotLight_L{i}");
                    leftLight.transform.SetParent(lightsContainer.transform);
                    leftLight.transform.localPosition = new Vector3(-halfWidth + 1.5f, h - 0.3f, z);
                    leftLight.transform.localRotation = Quaternion.Euler(30f, -90f, 0f);
                    var l = leftLight.AddComponent<Light>();
                    l.type = LightType.Spot;
                    l.color = new Color(1f, 0.95f, 0.85f); // Warm gallery light
                    l.intensity = 3f;
                    l.range = 5f;
                    l.spotAngle = 60f;
                    l.shadows = LightShadows.Soft;
                }

                // Spotlight on right wall
                if (i < hall.rightWallSlots)
                {
                    var rightLight = new GameObject($"SpotLight_R{i}");
                    rightLight.transform.SetParent(lightsContainer.transform);
                    rightLight.transform.localPosition = new Vector3(halfWidth - 1.5f, h - 0.3f, z);
                    rightLight.transform.localRotation = Quaternion.Euler(30f, 90f, 0f);
                    var l = rightLight.AddComponent<Light>();
                    l.type = LightType.Spot;
                    l.color = new Color(1f, 0.95f, 0.85f);
                    l.intensity = 3f;
                    l.range = 5f;
                    l.spotAngle = 60f;
                    l.shadows = LightShadows.Soft;
                }
            }

            // Ambient fill lights along ceiling center
            int numFills = Mathf.CeilToInt(d / 6f);
            for (int i = 0; i < numFills; i++)
            {
                var fillLight = new GameObject($"FillLight_{i}");
                fillLight.transform.SetParent(lightsContainer.transform);
                fillLight.transform.localPosition = new Vector3(0f, h - 0.2f, 1f + i * 6f);
                var l = fillLight.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(0.9f, 0.92f, 1f); // Slightly cool fill
                l.intensity = 1.5f;
                l.range = 8f;
                l.shadows = LightShadows.None;
            }
        }

        // ─── Helper Methods ─────────────────────────────────────────────────

        private Vector3 CalculateFramePosition(HallData hall, int wallSide, int positionIndex)
        {
            float halfWidth = hall.roomDimensions.x / 2f;
            float startZ = 2f;
            float spacing = hall.frameSpacing;
            float height = hall.frameHeight;

            return wallSide switch
            {
                0 => new Vector3(-halfWidth + 0.1f, height, startZ + positionIndex * spacing),
                1 => new Vector3(halfWidth - 0.1f, height, startZ + positionIndex * spacing),
                2 => new Vector3(0f, height, hall.roomDimensions.z - 0.3f),
                _ => Vector3.zero
            };
        }

        private Quaternion CalculateFrameRotation(int wallSide)
        {
            return wallSide switch
            {
                0 => Quaternion.Euler(0f, 90f, 0f),
                1 => Quaternion.Euler(0f, -90f, 0f),
                2 => Quaternion.Euler(0f, 180f, 0f),
                _ => Quaternion.identity
            };
        }

        private GameObject CreatePrimitive(string name, PrimitiveType type, Transform parent,
            Vector3 localPos, Vector3 localScale, Material material)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = localScale;
            obj.transform.localRotation = Quaternion.identity;

            if (material != null)
            {
                obj.GetComponent<Renderer>().sharedMaterial = material;
            }

            return obj;
        }

        private void SetStaticRecursive(GameObject go)
        {
            go.isStatic = true;
            foreach (Transform child in go.transform)
            {
                SetStaticRecursive(child.gameObject);
            }
        }

        /// <summary>
        /// Add a comment/note component to a GameObject for setup instructions.
        /// Uses a simple MonoBehaviour with a text field.
        /// </summary>
        private void AddCommentComponent(GameObject go, string comment)
        {
            // Since we can't add custom components from editor scripts before compilation,
            // we'll store setup notes in the GameObject name suffix and as a tag note.
            // In practice, use EditorNotes or a custom SetupNote MonoBehaviour.
            Debug.Log($"[SceneGenerator] SETUP NOTE on '{go.name}': {comment}");
        }

        // ─── Manifest Validation ────────────────────────────────────────────

        private void ValidateManifest()
        {
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), _manifestPath);
            if (!File.Exists(fullPath))
            {
                EditorUtility.DisplayDialog("Validation Failed", $"Manifest not found at:\n{fullPath}", "OK");
                return;
            }

            string json = File.ReadAllText(fullPath);
            var manifest = ScriptableObject.CreateInstance<GalleryManifest>();

            try
            {
                JsonUtility.FromJsonOverwrite(json, manifest);
            }
            catch (System.Exception ex)
            {
                EditorUtility.DisplayDialog("Validation Failed", $"JSON parse error:\n{ex.Message}", "OK");
                return;
            }

            var issues = new List<string>();

            // Check halls
            if (manifest.halls.Count == 0)
                issues.Add("⚠ No halls defined");

            foreach (var hall in manifest.halls)
            {
                if (string.IsNullOrEmpty(hall.hallId))
                    issues.Add("⚠ Hall with empty ID found");
                if (string.IsNullOrEmpty(hall.displayName))
                    issues.Add($"⚠ Hall '{hall.hallId}' has no display name");
                if (!string.IsNullOrEmpty(hall.nextHallId) &&
                    !manifest.halls.Exists(h => h.hallId == hall.nextHallId))
                    issues.Add($"⚠ Hall '{hall.hallId}' references non-existent next hall: {hall.nextHallId}");
            }

            // Check events
            if (manifest.events.Count == 0)
                issues.Add("⚠ No events defined");

            foreach (var evt in manifest.events)
            {
                if (string.IsNullOrEmpty(evt.eventId))
                    issues.Add("⚠ Event with empty ID found");
                if (string.IsNullOrEmpty(evt.hallId))
                    issues.Add($"⚠ Event '{evt.eventId}' has no hall assignment");
                if (!string.IsNullOrEmpty(evt.hallId) &&
                    !manifest.halls.Exists(h => h.hallId == evt.hallId))
                    issues.Add($"⚠ Event '{evt.eventId}' references non-existent hall: {evt.hallId}");
                if (string.IsNullOrEmpty(evt.imagePath))
                    issues.Add($"ℹ Event '{evt.eventId}' has no image path");
            }

            // Show results
            if (issues.Count == 0)
            {
                EditorUtility.DisplayDialog("Validation Passed ✓",
                    $"Manifest is valid!\nHalls: {manifest.halls.Count}\nEvents: {manifest.events.Count}",
                    "OK");
            }
            else
            {
                string issueList = string.Join("\n", issues);
                EditorUtility.DisplayDialog("Validation Issues",
                    $"Found {issues.Count} issue(s):\n\n{issueList}",
                    "OK");
            }
        }
    }
}
