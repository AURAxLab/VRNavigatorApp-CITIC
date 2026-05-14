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
using UnityEditor;
using UnityEditor.SceneManagement;
using VRNavigator.Core;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace VRNavigator.Editor
{
    /// <summary>
    /// CONSTRUCTOR MAESTRO DE LA GALERÍA (USADO SOLO EN EL EDITOR)
    /// 
    /// Esta clase es el corazón arquitectónico del proyecto VR Navigator.
    /// Funciona como un albañil digital. Al llamarla, lee el archivo 'gallery_manifest.json' 
    /// para entender cuántas salas existen y de qué tamaño son. 
    /// 
    /// Luego, utilizando física y trigonometría básica de Unity, instancia paredes, 
    /// techos, zócalos, iluminación volumétrica y coloca los marcos (`EventFrame`) 
    /// en la posición correcta.
    /// 
    /// Importante: Este código NO se ejecuta cuando el usuario tiene las gafas puestas.
    /// Esto se llama exclusivamente en el Editor de Unity (desde el menú superior)
    /// para pre-calcular los polígonos y salvar la escena limpia.
    /// </summary>
    public class FinalGalleryBuilder : EditorWindow
    {
        // ─── Palette ─────────────────────────────────────────────────────
        static readonly Color GOLD = new Color(0.83f, 0.69f, 0.22f);
        static readonly Color FRAME_BORDER = new Color(0.15f, 0.08f, 0.03f);
        static readonly Color BASEBOARD = new Color(0.3f, 0.25f, 0.2f);
        static readonly Color CROWN = new Color(0.85f, 0.82f, 0.78f);
        static readonly Color BENCH = new Color(0.35f, 0.25f, 0.15f);
        static readonly Color PILLAR = new Color(0.92f, 0.90f, 0.88f);
        static readonly Color POT = new Color(0.45f, 0.3f, 0.15f);
        static readonly Color PLANTG = new Color(0.2f, 0.55f, 0.2f);
        static readonly Color PLANTD = new Color(0.15f, 0.4f, 0.15f);
        static readonly Color LOBBY_BG = new Color(0.12f, 0.12f, 0.18f);

        const float WALL_MARGIN = 2.5f;
        const float FRAME_OFF = 0.08f;
        const float FRAME_Y = 1.65f;
        const float DOOR_W = 3f;

        // ─── Per-hall style config ───────────────────────────────────────
        struct HallStyle
        {
            public float width, height;
            public Color wallColor, floorColor, ceilingColor, accent;
            public float floorSmooth, lightIntensity;
            public Color lightColor;
            public string quote;
            public string bigStat;
        }

        static HallStyle GetStyle(string hallId, int idx)
        {
            switch (hallId)
            {
                case "origenes":
                    return new HallStyle {
                        width = 9f, height = 3.4f,
                        wallColor = new Color(0.96f, 0.93f, 0.87f),   // Crema cálido
                        floorColor = new Color(0.35f, 0.22f, 0.12f),  // Madera cálida
                        ceilingColor = new Color(0.94f, 0.91f, 0.85f),
                        accent = new Color(0.23f, 0.51f, 0.96f),      // Azul
                        floorSmooth = 0.4f, lightIntensity = 3.5f,
                        lightColor = new Color(1f, 0.92f, 0.78f),     // Luz cálida anaranjada
                        quote = "\"La computación en Costa Rica\nnació de un sueño compartido.\"",
                        bigStat = "1973\nPrimer programa de\ncomputación en la UCR"
                    };
                case "fundacion_citic":
                    return new HallStyle {
                        width = 10f, height = 3.8f,
                        wallColor = new Color(0.95f, 0.96f, 0.98f),   // Blanco azulado moderno
                        floorColor = new Color(0.25f, 0.23f, 0.22f),  // Mármol oscuro
                        ceilingColor = new Color(0.96f, 0.96f, 0.97f),
                        accent = new Color(0.06f, 0.72f, 0.51f),      // Verde
                        floorSmooth = 0.85f, lightIntensity = 4f,
                        lightColor = new Color(1f, 0.98f, 0.94f),     // Luz neutra
                        quote = "\"Un centro de investigación\nal servicio de la sociedad.\"",
                        bigStat = "2011\nNace el CITIC"
                    };
                case "lineas_investigacion":
                    return new HallStyle {
                        width = 11f, height = 4.2f,                   // Más amplia y alta
                        wallColor = new Color(0.94f, 0.93f, 0.96f),   // Tinte lila sutil
                        floorColor = new Color(0.2f, 0.18f, 0.22f),   // Oscuro con tinte morado
                        ceilingColor = new Color(0.93f, 0.92f, 0.95f),
                        accent = new Color(0.55f, 0.36f, 0.96f),      // Morado
                        floorSmooth = 0.8f, lightIntensity = 3.8f,
                        lightColor = new Color(0.95f, 0.93f, 1f),     // Luz fría-científica
                        quote = "\"Siete líneas de investigación.\nUn solo objetivo: innovar.\"",
                        bigStat = "7\nLíneas de\nInvestigación Activas"
                    };
                case "impacto_proyeccion":
                    return new HallStyle {
                        width = 9.5f, height = 4.0f,
                        wallColor = new Color(0.98f, 0.96f, 0.93f),   // Cálido elegante
                        floorColor = new Color(0.15f, 0.13f, 0.11f),  // Mármol negro
                        ceilingColor = new Color(0.95f, 0.94f, 0.91f),
                        accent = new Color(0.96f, 0.62f, 0.04f),      // Dorado
                        floorSmooth = 0.9f, lightIntensity = 4.5f,
                        lightColor = new Color(1f, 0.95f, 0.85f),     // Spotlight dorado
                        quote = "\"Del laboratorio al mundo:\nimpacto real, soluciones reales.\"",
                        bigStat = "150+\nPublicaciones\nInternacionales"
                    };
                case "sala_agente":
                    return new HallStyle {
                        width = 10f, height = 4.5f,
                        wallColor = new Color(0.12f, 0.12f, 0.16f),   // Oscuro futurista
                        floorColor = new Color(0.08f, 0.08f, 0.12f),  // Negro reflectivo
                        ceilingColor = new Color(0.1f, 0.1f, 0.14f),
                        accent = new Color(0.3f, 0.8f, 1f),           // Cyan eléctrico
                        floorSmooth = 0.95f, lightIntensity = 2.5f,
                        lightColor = new Color(0.8f, 0.9f, 1f),       // Luz fría futurista
                        quote = "\"Preguntame lo que querás.\nEstoy aquí para ayudarte.\"",
                        bigStat = "∞\nPosibilidades"
                    };
                default:
                    return new HallStyle {
                        width = 10f, height = 3.8f,
                        wallColor = new Color(0.97f, 0.97f, 0.97f),
                        floorColor = new Color(0.22f, 0.2f, 0.18f),
                        ceilingColor = new Color(0.95f, 0.94f, 0.92f),
                        accent = GOLD, floorSmooth = 0.8f, lightIntensity = 3f,
                        lightColor = new Color(1f, 0.98f, 0.94f),
                        quote = "", bigStat = ""
                    };
            }
        }

        [MenuItem("VR Navigator/🚀 Construir Galería Final Perfecta", false, 1)]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Gallery_Master";

            string jsonPath = Application.streamingAssetsPath + "/EventContent/gallery_manifest.json";
            if (!System.IO.File.Exists(jsonPath))
            {
                EditorUtility.DisplayDialog("Error", "No se encontró gallery_manifest.json", "OK");
                return;
            }
            var manifest = VRNavigator.Data.GalleryManifest.CreateFromJson(
                System.IO.File.ReadAllText(jsonPath));

            // Shared materials
            Material potMat = Lit(POT, 0.2f);
            Material plantMat = Lit(PLANTG, 0.05f);
            Material plantDk = Lit(PLANTD, 0.05f);
            Material benchMat = Lit(BENCH, 0.2f, 0.1f);
            Material pillarMat = Lit(PILLAR, 0.15f);
            Material baseboardMat = Lit(BASEBOARD, 0.3f);
            Material crownMat = Lit(CROWN, 0.1f);

            // Load Asset Artisan Prefabs (if they exist)
            var pBench = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Decorations/Bench_Prefab.prefab");
            var pPlant = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Decorations/Plant_Prefab.prefab");
            var pTrash = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Decorations/TrashBin_Prefab.prefab");
            var pPedestal = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Decorations/Pedestal_Prefab.prefab");
            var pStanchion = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Decorations/Stanchion_Prefab.prefab");
            var pLamp = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Decorations/WallLamp_Prefab.prefab");
            var pPlanter = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Decorations/Planter_Prefab.prefab");
            var pUCRSign = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Decorations/UCRSign_Prefab.prefab");

            // ─── Ornamental Flower Set (Asset Store — Game Asset Studio) ─
            var flowerPlants = new [] {
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ornamental Flower Set/Resources/Furniture01/FurniturePrefab/Furniture_foliageplant_08_lod_set.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ornamental Flower Set/Resources/Furniture01/FurniturePrefab/Furniture_foliageplant_09_lod_set.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ornamental Flower Set/Resources/Furniture01/FurniturePrefab/Furniture_foliageplant_10_lod_set.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ornamental Flower Set/Resources/Furniture01/FurniturePrefab/Furniture_foliageplant_11_lod_set.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ornamental Flower Set/Resources/Furniture01/FurniturePrefab/Furniture_foliageplant_12_lod_set.prefab"),
            };
            var flowerStands = new [] {
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ornamental Flower Set/Resources/Furniture01/FurniturePrefab/Furniture_flowerstand_01_lod_set.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ornamental Flower Set/Resources/Furniture01/FurniturePrefab/Furniture_flowerstand_02_lod_set.prefab"),
            };

            // ─── Decorative Stones (Asset Store — Pixelcloud) ────────────
            var stoneMeshes = new [] {
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Free/Stones/Mesh/Stone_1.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Free/Stones/Mesh/Stone_2.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Free/Stones/Mesh/Stone_3.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Free/Stones/Mesh/Stone_4.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Free/Stones/Mesh/Stone_5.fbx"),
            };
            // URP-compatible stone material (the Asset Store .mat uses Built-in RP → magenta)
            var stoneMat = Lit(new Color(0.45f, 0.42f, 0.38f), 0.35f, 0.02f);

            GameObject root = new GameObject("CiticGallery_Environment");
            float curZ = 0f;

            // ═══ ATMOSPHERE ═══
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.01f;
            RenderSettings.fogColor = new Color(0.06f, 0.06f, 0.1f);
            // Sunset / Skybox tweak
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.4f, 0.45f, 0.6f);
            RenderSettings.ambientEquatorColor = new Color(0.3f, 0.25f, 0.2f);
            RenderSettings.ambientGroundColor = new Color(0.1f, 0.1f, 0.1f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.15f, 0.16f, 0.18f); // Dark industrial fog
            RenderSettings.fogDensity = 0.035f;
            RenderSettings.fogMode = FogMode.Exponential;

            // Directional light (Sunset vibes)
            var dl = new GameObject("Sun").AddComponent<Light>();
            dl.transform.SetParent(root.transform);
            dl.transform.rotation = Quaternion.Euler(20f, -40f, 0f);
            dl.type = LightType.Directional;
            dl.intensity = 0.8f;
            dl.color = new Color(1f, 0.7f, 0.4f);
            dl.shadows = LightShadows.Soft;

            // ───────────────────────────────────────────────────────────────
            // LOBBY
            // ───────────────────────────────────────────────────────────────
            float lobW = 10f, lobH = 4.5f, lobD = 10f;
            var lobby = MakeRoom(root.transform, "Lobby_Entrance", curZ,
                lobW, lobH, lobD,
                Lit(new Color(0.97f, 0.97f, 0.97f), 0.1f),
                Lit(new Color(0.22f, 0.2f, 0.18f), 0.85f, 0.05f),
                Lit(new Color(0.95f, 0.94f, 0.92f), 0.05f),
                true, true);  // frontDoor=true so player can walk into first hall

            // Lobby decorations
            AddTrims(lobby, lobW, lobH, lobD, baseboardMat, crownMat);
            AddPillars(lobby, lobH, pillarMat);
            
            // ─── Rótulo UCR 3D ── (Positioned per manual scene placement)
            PlacePrefab(pUCRSign, lobby, new Vector3(-2.18f, 0.24f, 4.933f), Quaternion.Euler(0, 90, 0));
            // ─── Flower Stands (Asset Store — replacing procedural planters) ───
            PlacePrefab(Pick(flowerStands, 0), lobby, new Vector3(lobW/2 - 1.5f, 0, lobD/2), Quaternion.Euler(0, -90, 0));
            PlacePrefab(Pick(flowerPlants, 2), lobby, new Vector3(lobW/2 - 1.5f, 0.6f, lobD/2), Quaternion.Euler(0, 45, 0));

            // ─── Ornamental Plants (Asset Store — replacing procedural plants) ───
            PlacePrefab(Pick(flowerPlants, 0), lobby, new Vector3(-4.534f, -0.003f, 0.765f), Quaternion.identity);
            PlacePrefab(Pick(flowerPlants, 1), lobby, new Vector3(3.5f, 0, 2f), Quaternion.identity);
            PlacePrefab(Pick(flowerPlants, 2), lobby, new Vector3(-3.5f, 0, lobD - 1f), Quaternion.identity);
            PlacePrefab(Pick(flowerPlants, 3), lobby, new Vector3(3.5f, 0, lobD - 1f), Quaternion.identity);

            // ─── Decorative Stones (lobby accents) ───
            PlaceStone(Pick(stoneMeshes, 0), stoneMat, lobby, new Vector3(-lobW/2 + 3f, 0, 1.5f), Quaternion.Euler(0, 30, 0), 0.35f);
            PlaceStone(Pick(stoneMeshes, 1), stoneMat, lobby, new Vector3(lobW/2 - 2f, 0, lobD/2 + 1f), Quaternion.Euler(0, 120, 0), 0.25f);

            
            PlacePrefab(pTrash, lobby, new Vector3(-DOOR_W/2 - 0.5f, 0, lobD - 0.5f), Quaternion.identity);
            PlacePrefab(pTrash, lobby, new Vector3(DOOR_W/2 + 0.5f, 0, lobD - 0.5f), Quaternion.identity);

            // Lobby Banners
            var bannerMat = Lit(new Color(0.1f, 0.6f, 0.9f), 0.1f);
            Prim("Banner_L", PrimitiveType.Quad, lobby, V(-lobW/2 + 2f, lobH - 1f, 4f), V(1.5f, 3f, 1f), bannerMat).transform.rotation = Quaternion.Euler(0, 90, 0);
            Prim("Banner_R", PrimitiveType.Quad, lobby, V(lobW/2 - 2f, lobH - 1f, 4f), V(1.5f, 3f, 1f), bannerMat).transform.rotation = Quaternion.Euler(0, -90, 0);

            // Lobby Ambient Audio
            var lobAudio = lobby.gameObject.AddComponent<RoomAudioZone>();
            lobAudio.baseFrequency = 200f;
            lobAudio.volume = 0f; // No hum — only plays if real ambientTrack assigned
            var boxCol = lobby.gameObject.AddComponent<BoxCollider>();
            boxCol.isTrigger = true; boxCol.size = V(lobW, lobH, lobD); boxCol.center = V(0, lobH/2, lobD/2);

            // Lobby LED
            var lobbyLed = Emissive(GOLD, 2.5f);
            Prim("LED_C", PrimitiveType.Cube, lobby, V(0, .005f, lobD/2), V(.1f, .01f, lobD-1), lobbyLed);
            Prim("LED_L", PrimitiveType.Cube, lobby, V(-lobW/2+.15f, .005f, lobD/2), V(.04f, .01f, lobD-1), lobbyLed);
            Prim("LED_R", PrimitiveType.Cube, lobby, V(lobW/2-.15f, .005f, lobD/2), V(.04f, .01f, lobD-1), lobbyLed);

            // Lobby lighting
            PtLight(lobby, V(0, lobH-.5f, lobD/2), lobD+5, 4f);

            // Welcome sign
            MakeWelcomeSign(lobby, lobW, lobH);

            // Tutorial Sign
            MakeTutorialSign(lobby, lobW, lobH);

            // Note: OVARP Agent hologram is only in the final room (sala_agente)

            curZ += lobD;

            // ─── Lobby Exit Door Trigger ─────────────────────────────────
            // The lobby frontDoor gap exists. Add an invisible trigger zone
            // so HallDoorTrigger can transition the player to the first hall.
            string firstHallId = manifest.halls.Count > 0 ? manifest.halls[0].hallId : "";
            if (!string.IsNullOrEmpty(firstHallId))
            {
                MakeDoorTrigger(lobby, lobW, lobH, lobD, firstHallId, manifest);
            }

            // ───────────────────────────────────────────────────────────────
            // EXHIBITION HALLS
            // ───────────────────────────────────────────────────────────────
            int hIdx = 0;
            foreach (var hall in manifest.halls)
            {
                var evts = manifest.GetEventsForHall(hall.hallId);
                HallStyle s = GetStyle(hall.hallId, hIdx);

                int perWall = Mathf.CeilToInt(evts.Count / 2f);
                float d = Mathf.Max(8f, WALL_MARGIN * 2 + (perWall - 1) * 3f + 2f);
                float w = s.width, h = s.height, hw = w / 2f;

                Material wMat = Lit(s.wallColor, 0.1f);
                Material fMat = Lit(s.floorColor, s.floorSmooth, 0.05f);
                Material cMat = Lit(s.ceilingColor, 0.05f);
                bool hasExit = !string.IsNullOrEmpty(hall.nextHallId);

                var rm = MakeRoom(root.transform, $"Hall_{hall.hallId}", curZ,
                    w, h, d, wMat, fMat, cMat, true, hasExit);

                // ─── Ambient Audio Zone ──────────────────────────────────
                var rAudio = rm.gameObject.AddComponent<RoomAudioZone>();
                rAudio.baseFrequency = 100f + (hIdx * 20f);
                rAudio.volume = 0f; // Hum disabled — only plays if real ambientTrack is assigned
                rAudio.accentColorHex = "#" + ColorUtility.ToHtmlStringRGB(s.accent);
                var rBox = rm.gameObject.AddComponent<BoxCollider>();
                rBox.isTrigger = true; rBox.size = V(w, h, d); rBox.center = V(0, h/2, d/2);

                // ─── Trims & Pillars ─────────────────────────────────────
                AddTrims(rm, w, h, d, baseboardMat, crownMat);
                AddPillars(rm, h, pillarMat);

                // Note: Pedestals disabled as they were rendering as empty grey boxes
                // ─── Ornamental Flowers & Stones (Asset Store) ───────────
                // Flower stands at entrance corners (replacing procedural planters)
                PlacePrefab(Pick(flowerStands, hIdx), rm, V(-hw+.8f, 0, 0.5f), Quaternion.identity);
                PlacePrefab(Pick(flowerPlants, hIdx + 3), rm, V(-hw+.8f, 0.6f, 0.5f), Quaternion.Euler(0, hIdx * 30, 0));
                PlacePrefab(Pick(flowerStands, hIdx + 1), rm, V(hw-.8f, 0, 0.5f), Quaternion.identity);
                PlacePrefab(Pick(flowerPlants, hIdx + 4), rm, V(hw-.8f, 0.6f, 0.5f), Quaternion.Euler(0, hIdx * 55, 0));
                // Decorative stones near entrance
                PlaceStone(Pick(stoneMeshes, hIdx), stoneMat, rm, V(-hw+1.5f, 0, 0.3f), Quaternion.Euler(0, hIdx * 45f, 0), 0.3f);
                PlaceStone(Pick(stoneMeshes, hIdx + 2), stoneMat, rm, V(hw-1.5f, 0, 0.3f), Quaternion.Euler(0, hIdx * 60f + 20f, 0), 0.25f);
                if (d > 10f && hasExit) {
                    // Ornamental plants near exit, away from frame zone
                    PlacePrefab(Pick(flowerPlants, hIdx * 2), rm, V(-DOOR_W/2 - 1.0f, 0, d-0.5f), Quaternion.identity);
                    PlacePrefab(Pick(flowerPlants, hIdx * 2 + 1), rm, V(DOOR_W/2 + 1.0f, 0, d-0.5f), Quaternion.identity);
                }

                if (hasExit) {
                    PlacePrefab(pTrash, rm, V(DOOR_W/2 + 0.5f, 0, d - 0.5f), Quaternion.identity);
                }

                // ─── LED Floor Strips (sala accent) ──────────────────────
                var led = Emissive(s.accent, 3f);
                Prim("LED_C", PrimitiveType.Cube, rm, V(0,.005f,d/2), V(.08f,.01f,d-.5f), led);
                Prim("LED_L", PrimitiveType.Cube, rm, V(-hw+.15f,.005f,d/2), V(.04f,.01f,d-.5f), led);
                Prim("LED_R", PrimitiveType.Cube, rm, V(hw-.15f,.005f,d/2), V(.04f,.01f,d-.5f), led);

                // ─── Accent Wall Stripes ─────────────────────────────────
                var acMat = Lit(s.accent, 0.5f, 0.1f);
                Prim("Acc_L", PrimitiveType.Cube, rm, V(-hw+.01f, h*.75f, d/2), V(.02f,.06f,d), acMat);
                Prim("Acc_R", PrimitiveType.Cube, rm, V(hw-.01f, h*.75f, d/2), V(.02f,.06f,d), acMat);

                // ─── Lighting (per-hall color temperature) ───────────────
                var mainLight = PtLight(rm, V(0, h-.5f, d/2), d+5, s.lightIntensity);
                mainLight.color = s.lightColor;
                if (d > 10f) {
                    var l2 = PtLight(rm, V(0, h-.5f, d*.25f), d, s.lightIntensity * 0.7f);
                    l2.color = s.lightColor;
                    var l3 = PtLight(rm, V(0, h-.5f, d*.75f), d, s.lightIntensity * 0.7f);
                    l3.color = s.lightColor;
                }

                // Note: Quotes and Big Stats disabled to prevent overlapping with image frames

                // ─── Ventanales falsos (excepto sala_agente) ─────────────
                if (hall.hallId != "sala_agente" && d > 9f)
                {
                    var skyMat = Emissive(new Color(0.4f, 0.6f, 0.9f), 1.5f); // Cielo azul
                    // Ventana izquierda
                    Prim("WinFrame_L", PrimitiveType.Cube, rm,
                        V(-hw+.02f, h*0.6f, d*0.5f), V(.04f, 1f, 1.5f), Lit(BASEBOARD, 0.3f));
                    Prim("WinGlass_L", PrimitiveType.Quad, rm,
                        V(-hw+.06f, h*0.6f, d*0.5f), V(1.4f, 0.9f, 1f), skyMat)
                        .transform.localRotation = Quaternion.Euler(0, 90, 0);
                    // Ventana derecha
                    Prim("WinFrame_R", PrimitiveType.Cube, rm,
                        V(hw-.02f, h*0.6f, d*0.5f), V(.04f, 1f, 1.5f), Lit(BASEBOARD, 0.3f));
                    Prim("WinGlass_R", PrimitiveType.Quad, rm,
                        V(hw-.06f, h*0.6f, d*0.5f), V(1.4f, 0.9f, 1f), skyMat)
                        .transform.localRotation = Quaternion.Euler(0, -90, 0);
                }

                // ─── Gamification: Interactive Servers ───────────────────
                if (hall.hallId == "origenes")
                {
                    var pcGrp = new GameObject("InteractiveServerGrp");
                    pcGrp.transform.SetParent(rm);
                    pcGrp.transform.localPosition = V(hw - 1.5f, 0.5f, d/2f);
                    
                    var sv = Prim("TheServer", PrimitiveType.Cube, pcGrp.transform, Vector3.zero, V(0.6f, 1f, 0.8f), Lit(new Color(0.2f,0.22f,0.25f), 0.2f));
                    Prim("TapeDr", PrimitiveType.Cube, sv.transform, V(0, 0.3f, -0.4f), V(0.4f, 0.2f, 0.1f), Lit(new Color(0.05f, 0.05f, 0.05f), 0.2f));
                    var ledLight = Prim("LED", PrimitiveType.Cube, sv.transform, V(0.15f, 0.35f, -0.45f), V(0.02f, 0.02f, 0.02f), Emissive(Color.red, 2f));
                    sv.AddComponent<InteractiveServer>();
                }

                // ─── Frames ──────────────────────────────────────────────
                var leftE = new List<VRNavigator.Data.EventData>();
                var rightE = new List<VRNavigator.Data.EventData>();
                foreach (var e in evts) { if (e.wallSide == 0) leftE.Add(e); else if (e.wallSide == 1) rightE.Add(e); }
                PlaceFrames(rm, leftE, 0, w, d);
                PlaceFrames(rm, rightE, 1, w, d);
                FrameSpots(rm, leftE, 0, w, h, d, s.lightColor);
                FrameSpots(rm, rightE, 1, w, h, d, s.lightColor);

                // ─── Hall Sign ───────────────────────────────────────────
                MakeHallSign(rm, hall, h, s.accent);

                // ─── Gamification: Constellation Stars ───────────────────
                // Note: Disabled to remove unexplained floating grey spheres on ceiling
                // foreach (var e in evts)
                // {
                //     float xPos = Random.Range(-hw + 2f, hw - 2f);
                //     float zPos = Random.Range(2f, d - 2f);
                //     var star = Prim($"Star_{e.eventId}", PrimitiveType.Sphere, rm, V(xPos, h - 0.05f, zPos), V(0.15f, 0.15f, 0.15f), Emissive(Color.gray, 0.1f));
                // }

                // ─── Finale Agent ────────────────────────────────────────
                if (hall.hallId == "sala_agente")
                {
                    var endTarget = new GameObject("Spawn_Final_Agent");
                    endTarget.transform.position = V(0, 0.5f, curZ + d - 2f);
                    endTarget.transform.rotation = Quaternion.Euler(0, 180, 0);

                    // 🌿 Jardín decorativo en la sala del agente
                    MakeGardenCorner(rm, flowerPlants, flowerStands, stoneMeshes, stoneMat, w, h, d);
                }

                // ─── Door Trigger to NEXT hall ──────────────────────────
                if (hasExit)
                {
                    MakeDoorTrigger(rm, w, h, d, hall.nextHallId, manifest);
                }

                curZ += d;
                hIdx++;
            }

            // ─── Loader ──────────────────────────────────────────────────
            new GameObject("SimpleGalleryLoader").AddComponent<SimpleGalleryLoader>();

            // ─── Speed Booster & Mechanics (movimiento rápido garantizado) ───────────
            var booster = new GameObject("VR_Mechanics");
            booster.AddComponent<SpeedBooster>();
            booster.AddComponent<PlayerFootsteps>();
            booster.AddComponent<VRTunnelingVignette>();
            booster.AddComponent<VRTeleportLaser>();
            var menu = booster.AddComponent<VRNavigator.UI.PlayerMenu>();
            menu.speedBooster = booster.GetComponent<SpeedBooster>();
            menu.tunnelingVignette = booster.GetComponent<VRTunnelingVignette>();
            menu.teleportLaser = booster.GetComponent<VRTeleportLaser>();

            // ─── OVARP Agent Manager & Gamification ───────────────────────
            var gamificationTools = new GameObject("GamificationTools");
            gamificationTools.AddComponent<ConstellationManager>();

            var am = gamificationTools.AddComponent<AgentManager>();
            var eTgt = GameObject.Find("Spawn_Final_Agent");
            if (eTgt) am.finalHallSpawnPoint = eTgt.transform;

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Gallery_Master.unity");
            Debug.Log("[Gallery] ✅ ¡Galería completa con variación atmosférica por sala!");
            EditorUtility.DisplayDialog("¡Listo!",
                "Galería creada con:\n" +
                "• Variación atmosférica única por sala\n" +
                "• 🌺 Plantas ornamentales reales (Asset Store)\n" +
                "• 🪨 Piedras decorativas PBR en cada sala\n" +
                "• Ventanales falsos con cielo\n" +
                "• LED strips, pisos reflectivos\n" +
                "• SpeedBooster (WASD rápido + Shift=sprint)\n\n" +
                "1. Arrastrá tu OVRPlayerController (0, 1.5, 2)\n" +
                "2. ¡Play! — WASD para moverse, Shift=correr",
                "¡Vamos!");
        }

        // ═══════════════════════════════════════════════════════════════════
        // ROOM CONSTRUCTION
        // ═══════════════════════════════════════════════════════════════════
        static Transform MakeRoom(Transform parent, string name, float z,
            float w, float h, float d, Material wall, Material floor, Material ceil,
            bool backDoor, bool frontDoor)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent);
            obj.transform.position = new Vector3(0, 0, z);
            var t = obj.transform;
            float hw = w / 2f;
            float sw = (w - DOOR_W) / 2f;

            Prim("Floor", PrimitiveType.Cube, t, V(0,-.05f,d/2), V(w,.1f,d), floor);
            Prim("Ceil", PrimitiveType.Cube, t, V(0,h+.05f,d/2), V(w,.1f,d), ceil);
            Prim("WallL", PrimitiveType.Cube, t, V(-hw-.05f,h/2,d/2), V(.1f,h,d), wall);
            Prim("WallR", PrimitiveType.Cube, t, V(hw+.05f,h/2,d/2), V(.1f,h,d), wall);

            // Back wall
            if (backDoor) {
                Prim("BkL", PrimitiveType.Cube, t, V(-hw+sw/2, h/2, -.05f), V(sw,h,.1f), wall);
                Prim("BkR", PrimitiveType.Cube, t, V(hw-sw/2, h/2, -.05f), V(sw,h,.1f), wall);
                Prim("BkA", PrimitiveType.Cube, t, V(0,h-.25f,-.05f), V(DOOR_W,.5f,.1f), wall);
            } else {
                Prim("BkW", PrimitiveType.Cube, t, V(0,h/2,-.05f), V(w,h,.1f), wall);
            }

            // Front wall
            if (frontDoor) {
                Prim("FrL", PrimitiveType.Cube, t, V(-hw+sw/2, h/2, d+.05f), V(sw,h,.1f), wall);
                Prim("FrR", PrimitiveType.Cube, t, V(hw-sw/2, h/2, d+.05f), V(sw,h,.1f), wall);
                Prim("FrA", PrimitiveType.Cube, t, V(0,h-.25f,d+.05f), V(DOOR_W,.5f,.1f), wall);
            } else {
                Prim("FrW", PrimitiveType.Cube, t, V(0,h/2,d+.05f), V(w,h,.1f), wall);
            }
            return t;
        }

        static void AddTrims(Transform rm, float w, float h, float d, Material bb, Material cr)
        {
            float hw = w/2f;
            Prim("BB_L", PrimitiveType.Cube, rm, V(-hw+.03f,.075f,d/2), V(.06f,.15f,d), bb);
            Prim("BB_R", PrimitiveType.Cube, rm, V(hw-.03f,.075f,d/2), V(.06f,.15f,d), bb);
            Prim("CR_L", PrimitiveType.Cube, rm, V(-hw+.04f,h-.05f,d/2), V(.08f,.1f,d), cr);
            Prim("CR_R", PrimitiveType.Cube, rm, V(hw-.04f,h-.05f,d/2), V(.08f,.1f,d), cr);
        }

        static void AddPillars(Transform rm, float h, Material m)
        {
            Prim("PilL", PrimitiveType.Cube, rm, V(-DOOR_W/2-.1f, h/2, 0), V(.2f,h,.2f), m);
            Prim("PilR", PrimitiveType.Cube, rm, V(DOOR_W/2+.1f, h/2, 0), V(.2f,h,.2f), m);
        }

        /// <summary>
        /// Creates a HallDoorTrigger zone at the FRONT exit of a room.
        /// The trigger is an invisible box collider placed in the doorway opening.
        /// When the player walks into it, the HallDoorTrigger auto-transitions after a short delay.
        /// </summary>
        static void MakeDoorTrigger(Transform rm, float roomW, float roomH, float roomD, string targetHallId, VRNavigator.Data.GalleryManifest manifest)
        {
            var doorObj = new GameObject($"DoorTrigger_{targetHallId}");
            doorObj.transform.SetParent(rm);
            doorObj.transform.localPosition = V(0, roomH / 2f, roomD);

            // Trigger collider spanning the door opening
            var col = doorObj.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = V(DOOR_W, roomH, 1.5f);  // 1.5m deep trigger zone
            col.center = Vector3.zero;

            // Add the transition component
            var trigger = doorObj.AddComponent<HallDoorTrigger>();
            trigger.Initialize(targetHallId);

            // Small directional label at the floor glow (no large floating panel)
            var hallData = manifest.halls.Find(h => h.hallId == targetHallId);
            string label = hallData != null ? $"→ {hallData.displayName}" : $"→ {targetHallId}";
            MakeFloatingText(rm, label,
                V(0, 0.15f, roomD), Quaternion.Euler(90, 0, 0),
                50, new Color(0.8f, 0.9f, 1f), FontStyles.Bold, 1500, 200);

            // Emissive accent strip on the floor at the doorway
            var portalGlow = Emissive(new Color(0.3f, 0.8f, 1f), 2.5f);
            var glowStrip = Prim("PortalGlow", PrimitiveType.Cube, rm,
                V(0, 0.01f, roomD), V(DOOR_W, 0.02f, 0.3f), portalGlow);
        }

        // ═══════════════════════════════════════════════════════════════════
        // WELCOME SIGN
        // ═══════════════════════════════════════════════════════════════════
        static void MakeWelcomeSign(Transform lobby, float w, float h)
        {
            var sign = new GameObject("WelcomeSign");
            sign.transform.SetParent(lobby); sign.transform.localPosition = V(0, h/2+.3f, .12f);

            Prim("BG", PrimitiveType.Cube, sign.transform, Vector3.zero, V(5,2,.05f), Lit(LOBBY_BG,.3f));
            Prim("BT", PrimitiveType.Cube, sign.transform, V(0,1.02f,-.01f), V(5.1f,.04f,.07f), Lit(GOLD,.7f,.9f));
            Prim("BB", PrimitiveType.Cube, sign.transform, V(0,-1.02f,-.01f), V(5.1f,.04f,.07f), Lit(GOLD,.7f,.9f));

            MakeFloatingText(sign.transform, "🏛️  Galería Virtual", V(0,.35f,.03f),
                Quaternion.Euler(0,180,0), 200, new Color(1,.95f,.8f), FontStyles.Bold, 4000, 500);
            MakeFloatingText(sign.transform, "Historia del CITIC y la ECCI\nUniversidad de Costa Rica",
                V(0,-.05f,.03f), Quaternion.Euler(0,180,0), 110,
                new Color(.85f,.82f,.7f), FontStyles.Normal, 4000, 400);
            MakeFloatingText(sign.transform, "Caminá hacia adelante para iniciar el recorrido  →",
                V(0,-.45f,.03f), Quaternion.Euler(0,180,0), 65,
                new Color(.6f,.6f,.55f), FontStyles.Italic, 4000, 200);

            var spot = PtLight(lobby, V(0,h-.3f,3), 8, 6);
            spot.type = LightType.Spot; spot.spotAngle = 70;
            spot.transform.localRotation = Quaternion.Euler(30,180,0);
        }

        static void MakeTutorialSign(Transform lobby, float w, float h)
        {
            var sign = new GameObject("TutorialSign");
            sign.transform.SetParent(lobby); sign.transform.localPosition = V(w/2 - 0.05f, h/2 - 0.5f, 5f);
            sign.transform.localRotation = Quaternion.Euler(0, -90, 0);

            Prim("BG", PrimitiveType.Cube, sign.transform, Vector3.zero, V(3, 2.5f, .05f), Lit(new Color(0.1f, 0.1f, 0.15f), .3f));

            MakeFloatingText(sign.transform, "🎮 Controles", V(0, 0.9f, .03f),
                Quaternion.Euler(0,180,0), 120, GOLD, FontStyles.Bold, 2500, 300);

            string controls = "🕹️ <b>Joystick / WASD</b>: Movimiento\n\n" +
                              "🖱️ <b>Gatillo / Click</b>: Teletransportarse / Botones de Audio\n\n" +
                              "⚙️ <b>Menu / Tab</b>: Opciones y Reinicio\n\n" +
                              "🎙️ <b>Micrófono</b>: Hablá con el agente (Lobby / Final)";
                              
            MakeFloatingText(sign.transform, controls, V(0, -0.2f, .03f),
                Quaternion.Euler(0,180,0), 65, new Color(.9f, .9f, .9f), FontStyles.Normal, 2800, 1600);
        }

        // ═══════════════════════════════════════════════════════════════════
        // GARDEN CORNER  (sala_agente — lush decorative garden)
        // ═══════════════════════════════════════════════════════════════════
        static void MakeGardenCorner(Transform parent, GameObject[] plants, GameObject[] stands,
            GameObject[] stones, Material stoneMat, float roomW, float roomH, float roomD)
        {
            // Place garden in the right-back corner of the room
            float hw = roomW / 2f;
            float cx = hw - 2.5f;       // Right side
            float cz = roomD - 3f;      // Near back wall

            var garden = new GameObject("GardenCorner");
            garden.transform.SetParent(parent);
            garden.transform.localPosition = V(cx, 0, cz);

            // ─── Large raised soil bed ────────────────────────────────────
            var soilCol = new Color(0.13f, 0.09f, 0.04f);
            Prim("SoilBed", PrimitiveType.Cube, garden.transform,
                V(0, 0.03f, 0), V(4.2f, 0.06f, 4f),
                Lit(soilCol, 0.05f));

            // ─── Decorative stone border (L-shaped, corner feel) ─────────
            var borderMat = Lit(new Color(0.38f, 0.36f, 0.33f), 0.4f);
            Prim("Brd_F", PrimitiveType.Cube, garden.transform, V(0, 0.07f, -2.05f), V(4.3f, 0.14f, 0.1f), borderMat);
            Prim("Brd_B", PrimitiveType.Cube, garden.transform, V(0, 0.07f,  2.05f), V(4.3f, 0.14f, 0.1f), borderMat);
            Prim("Brd_L", PrimitiveType.Cube, garden.transform, V(-2.15f, 0.07f, 0),  V(0.1f, 0.14f, 4.2f), borderMat);
            Prim("Brd_R", PrimitiveType.Cube, garden.transform, V( 2.15f, 0.07f, 0),  V(0.1f, 0.14f, 4.2f), borderMat);

            // ─── Dense plant cluster (all 5 species × 2 layers) ──────────
            // Back row (taller, against wall)
            PlacePrefab(Pick(plants, 0), garden.transform, V(-1.4f, 0.06f, 1.2f),  Quaternion.Euler(0,  15, 0));
            PlacePrefab(Pick(plants, 1), garden.transform, V(-0.3f, 0.06f, 1.5f),  Quaternion.Euler(0, -30, 0));
            PlacePrefab(Pick(plants, 2), garden.transform, V( 0.9f, 0.06f, 1.3f),  Quaternion.Euler(0, 100, 0));
            PlacePrefab(Pick(plants, 3), garden.transform, V( 1.6f, 0.06f, 0.8f),  Quaternion.Euler(0, 200, 0));
            // Middle row
            PlacePrefab(Pick(plants, 4), garden.transform, V(-1.0f, 0.06f, 0.2f),  Quaternion.Euler(0,  65, 0));
            PlacePrefab(Pick(plants, 0), garden.transform, V( 0.5f, 0.06f, 0.0f),  Quaternion.Euler(0, 140, 0));
            PlacePrefab(Pick(plants, 2), garden.transform, V( 1.5f, 0.06f, -0.3f), Quaternion.Euler(0, 260, 0));
            // Front row (shorter accent)
            PlacePrefab(Pick(plants, 1), garden.transform, V(-0.6f, 0.06f, -1.0f), Quaternion.Euler(0, -75, 0));
            PlacePrefab(Pick(plants, 3), garden.transform, V( 0.7f, 0.06f, -1.2f), Quaternion.Euler(0, 310, 0));
            PlacePrefab(Pick(plants, 4), garden.transform, V(-1.5f, 0.06f, -0.6f), Quaternion.Euler(0,  45, 0));

            // ─── Flower stands with pots on top ─────────────────────────
            PlacePrefab(Pick(stands, 0), garden.transform, V(-0.2f, 0.06f, 0.6f),  Quaternion.Euler(0, 20, 0));
            PlacePrefab(Pick(plants, 2), garden.transform, V(-0.2f, 0.65f, 0.6f),  Quaternion.Euler(0, 50, 0));
            PlacePrefab(Pick(stands, 1), garden.transform, V( 1.0f, 0.06f, -0.7f), Quaternion.Euler(0, -55, 0));
            PlacePrefab(Pick(plants, 4), garden.transform, V( 1.0f, 0.65f, -0.7f), Quaternion.Euler(0, 135, 0));

            // ─── Decorative stones (dense natural scatter) ───────────────
            PlaceStone(Pick(stones, 0), stoneMat, garden.transform, V(-1.7f, 0.06f, -1.5f), Quaternion.Euler(0,  20, 5),  0.35f);
            PlaceStone(Pick(stones, 1), stoneMat, garden.transform, V( 1.8f, 0.06f,  1.5f), Quaternion.Euler(0,  90, 0),  0.3f);
            PlaceStone(Pick(stones, 2), stoneMat, garden.transform, V( 0.3f, 0.06f, -1.6f), Quaternion.Euler(0, 155, 0),  0.4f);
            PlaceStone(Pick(stones, 3), stoneMat, garden.transform, V(-0.8f, 0.06f,  1.6f), Quaternion.Euler(0, 240, 4),  0.25f);
            PlaceStone(Pick(stones, 4), stoneMat, garden.transform, V( 1.9f, 0.06f, -0.5f), Quaternion.Euler(0, 310, 0),  0.28f);
            PlaceStone(Pick(stones, 0), stoneMat, garden.transform, V(-1.8f, 0.06f,  0.3f), Quaternion.Euler(0, 130, -3), 0.2f);
            PlaceStone(Pick(stones, 2), stoneMat, garden.transform, V( 0.9f, 0.06f,  1.7f), Quaternion.Euler(0,  55, 0),  0.18f);
            PlaceStone(Pick(stones, 4), stoneMat, garden.transform, V(-0.4f, 0.06f, -1.8f), Quaternion.Euler(0, 190, 0),  0.22f);

            // ─── Moss / ground-cover patches ─────────────────────────────
            var mossMat = Lit(new Color(0.12f, 0.28f, 0.08f), 0.05f);
            Prim("Moss1", PrimitiveType.Cube, garden.transform, V(-0.5f, 0.04f,  0.5f), V(0.8f, 0.01f, 0.6f), mossMat);
            Prim("Moss2", PrimitiveType.Cube, garden.transform, V( 1.0f, 0.04f, -0.2f), V(0.6f, 0.01f, 0.5f), mossMat);
            Prim("Moss3", PrimitiveType.Cube, garden.transform, V(-1.2f, 0.04f,  1.0f), V(0.7f, 0.01f, 0.7f), mossMat);
            Prim("Moss4", PrimitiveType.Cube, garden.transform, V( 0.2f, 0.04f,  1.3f), V(0.5f, 0.01f, 0.4f), mossMat);

            // ─── Warm spotlights illuminating the garden ──────────────────
            var spot1 = PtLight(parent, V(cx - 0.5f, roomH - 0.6f, cz + 0.5f), 8f, 5f);
            spot1.color = new Color(1f, 0.93f, 0.8f);
            spot1.type = LightType.Spot; spot1.spotAngle = 70;
            spot1.transform.localRotation = Quaternion.Euler(75, 0, 0);

            var spot2 = PtLight(parent, V(cx + 0.5f, roomH - 0.6f, cz - 1f), 7f, 3.5f);
            spot2.color = new Color(0.95f, 1f, 0.9f);
            spot2.type = LightType.Spot; spot2.spotAngle = 60;
            spot2.transform.localRotation = Quaternion.Euler(80, 0, 0);

            // ─── Green emissive ground glow ───────────────────────────────
            Prim("GardenGlow", PrimitiveType.Cube, garden.transform,
                V(0, 0.008f, 0), V(3f, 0.01f, 2.8f),
                Emissive(new Color(0.1f, 0.35f, 0.08f), 0.6f));

            // ─── Small "Jardín" label ─────────────────────────────────────
            MakeFloatingText(garden.transform, "🌿 Jardín Interior",
                V(0, 0.2f, -2.2f), Quaternion.Euler(50, 0, 0),
                55, new Color(0.6f, 0.8f, 0.5f), FontStyles.Italic, 1500, 200);
        }

        // ═══════════════════════════════════════════════════════════════════
        // HALL SIGN
        // ═══════════════════════════════════════════════════════════════════
        static void MakeHallSign(Transform rm, VRNavigator.Data.HallData hall, float h, Color accent)
        {
            var sign = new GameObject($"Sign_{hall.hallId}");
            // Position sign ABOVE the back door, on the outside face (z=-0.1)
            // so approaching players can read it before entering
            sign.transform.SetParent(rm); sign.transform.localPosition = V(0, h-1.0f, -0.1f);

            var bgCol = Color.Lerp(accent, Color.black, 0.75f);
            Prim("BG", PrimitiveType.Cube, sign.transform, Vector3.zero, V(4f,.4f,.03f), Lit(bgCol,.3f));
            Prim("AccLine", PrimitiveType.Cube, sign.transform, V(0,-.21f,-.005f), V(4f,.02f,.04f), Lit(accent,.6f,.2f));

            // Euler(0,0,0): TMP faces -Z (toward approaching player from previous room)
            MakeFloatingText(sign.transform,
                $"{hall.displayName}\n<size=60%>{hall.eraPeriod}</size>",
                V(0, 0, -.02f), Quaternion.Euler(0, 0, 0),
                120, new Color(1, .95f, .8f), FontStyles.Bold, 3500, 350);
        }

        // ═══════════════════════════════════════════════════════════════════
        // EVENT FRAME
        // ═══════════════════════════════════════════════════════════════════
        static void PlaceFrames(Transform rm, List<VRNavigator.Data.EventData> evts, int side, float w, float d)
        {
            if (evts.Count == 0) return;
            float hw = w/2f, usable = d - WALL_MARGIN*2;
            float sp = evts.Count > 1 ? usable / (evts.Count - 1) : 0;

            for (int i = 0; i < evts.Count; i++)
            {
                float z = WALL_MARGIN + (evts.Count > 1 ? i * sp : usable / 2f);
                float x = side == 0 ? -hw + FRAME_OFF : hw - FRAME_OFF;
                var rot = Quaternion.Euler(0, side == 0 ? 90 : -90, 0);
                MakeFrame(evts[i], V(x, FRAME_Y, z), rot, rm);
            }
        }

        static GameObject MakeFrame(VRNavigator.Data.EventData evt, Vector3 pos, Quaternion rot, Transform parent)
        {
            var fr = new GameObject($"EventFrame_{evt.eventId}");
            fr.transform.SetParent(parent, false);
            fr.transform.localPosition = pos;
            fr.transform.localRotation = rot;

            // Frame border
            Prim("Border", PrimitiveType.Cube, fr.transform, Vector3.zero, V(2,.16f,.04f), Lit(FRAME_BORDER,.2f));

            // Image Quad — bigger
            var sMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = Color.black };
            var img = GameObject.CreatePrimitive(PrimitiveType.Quad);
            img.name = "ImageSurface";
            img.transform.SetParent(fr.transform, false);
            img.transform.localPosition = V(0, 0, .03f);
            img.transform.localRotation = Quaternion.Euler(0, 180, 0);
            img.transform.localScale = V(1.8f, 1.4f, 1);
            img.GetComponent<Renderer>().sharedMaterial = sMat;

            // Info panel below
            Prim("InfoBG", PrimitiveType.Cube, fr.transform, V(0,-1.05f,.01f), V(2,.35f,.03f),
                Lit(new Color(.08f,.06f,.04f),.2f));
            Prim("GoldLine", PrimitiveType.Cube, fr.transform, V(0,-.87f,.02f), V(2,.02f,.035f),
                Lit(GOLD,.7f,.9f));

            // Title canvas — Euler(0,180,0) to face viewer
            var tCanvas = MakeWorldCanvas(fr.transform, V(0,-1f,.035f), Quaternion.Euler(0,180,0), 1800, 300);
            var titleTxt = AddTMP(tCanvas, "TitleText", 80, new Color(1,.95f,.75f),
                TextAlignmentOptions.Center, FontStyles.Bold, 1700, 180, V(0,50,0));
            var dateTxt = AddTMP(tCanvas, "DateText", 55, new Color(.9f,.85f,.65f),
                TextAlignmentOptions.Center, FontStyles.Normal, 1700, 70, V(0,-70,0));

            // Side description panel
            Prim("DescBG", PrimitiveType.Cube, fr.transform, V(1.3f,-.2f,.01f), V(.55f,1.2f,.02f),
                Lit(new Color(.95f,.93f,.9f),.1f));
            var dCanvas = MakeWorldCanvas(fr.transform, V(1.3f,-.2f,.025f), Quaternion.Euler(0,180,0), 500, 1100);
            var descTxt = AddTMP(dCanvas, "DescText", 40, new Color(.15f,.12f,.1f),
                TextAlignmentOptions.TopLeft, FontStyles.Normal, 460, 1050, Vector3.zero);

            // EventDisplay component
            var disp = fr.AddComponent<EventDisplay>();
            var so = new SerializedObject(disp);
            so.FindProperty("imageRenderer").objectReferenceValue = img.GetComponent<Renderer>();
            so.FindProperty("titleText").objectReferenceValue = titleTxt;
            so.FindProperty("dateText").objectReferenceValue = dateTxt;
            so.FindProperty("summaryText").objectReferenceValue = descTxt;
            
            var audioSrc = fr.AddComponent<AudioSource>();
            audioSrc.spatialBlend = 1.0f;
            audioSrc.minDistance = 1.5f;
            audioSrc.maxDistance = 6f;
            so.FindProperty("narrationAudioSource").objectReferenceValue = audioSrc;

            // Audio Visualizer/Indicator (inside desc box, bottom)
            var ind = Prim("AudioIndicator", PrimitiveType.Sphere, fr.transform, V(1.1f, -0.72f, 0.035f), V(0.1f, 0.1f, 0.06f), Emissive(new Color(0.2f, 0.8f, 1f), 2f));
            ind.SetActive(false);
            so.FindProperty("voiceoverIndicator").objectReferenceValue = ind;

            // Simple 3D Audio Buttons (inside desc box, bottom row)
            AddAudioButton(fr.transform, disp, "▶", V(1.2f, -0.72f, 0.035f), "ToggleVoiceover");
            AddAudioButton(fr.transform, disp, "🔁", V(1.4f, -0.72f, 0.035f), "RestartVoiceover");

            so.ApplyModifiedProperties();

            return fr;
        }

        static void AddAudioButton(Transform parent, EventDisplay dispatcher, string symbol, Vector3 pos, string methodName)
        {
            var btn = Prim($"Btn_{symbol}", PrimitiveType.Cube, parent, pos, V(0.2f, 0.2f, 0.02f), Lit(new Color(0.2f, 0.2f, 0.2f), 0.2f));
            btn.AddComponent<BoxCollider>(); // Make clickable
            var btnEvt = btn.AddComponent<VRNavigator.UI.SimpleInvokeButton>();
            btnEvt.target = dispatcher;
            btnEvt.methodName = methodName;

            MakeFloatingText(btn.transform, symbol, V(0,0,-0.015f), Quaternion.Euler(0,180,0), 80, GOLD, TMPro.FontStyles.Bold, 200, 200);
        }

        static void FrameSpots(Transform rm, List<VRNavigator.Data.EventData> evts,
            int side, float w, float h, float d, Color col)
        {
            if (evts.Count == 0) return;
            float hw = w/2f, usable = d - WALL_MARGIN*2;
            float sp = evts.Count > 1 ? usable/(evts.Count-1) : 0;
            for (int i = 0; i < evts.Count; i++)
            {
                float z = WALL_MARGIN + (evts.Count > 1 ? i*sp : usable/2);
                float x = side == 0 ? -hw+2 : hw-2;
                var s = new GameObject($"Spot_{side}_{i}");
                s.transform.SetParent(rm); s.transform.localPosition = V(x, h-.3f, z);
                s.transform.localRotation = Quaternion.Euler(35, side==0?-90:90, 0);
                var l = s.AddComponent<Light>();
                l.type = LightType.Spot; l.color = col;
                l.intensity = 5; l.range = 6; l.spotAngle = 55;
                l.shadows = LightShadows.None;
            }
        }

        static void PlacePrefab(GameObject prefab, Transform parent, Vector3 pos, Quaternion rot)
        {
            if (prefab == null) return;
            var obj = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (obj != null) {
                obj.transform.SetParent(parent);
                obj.transform.localPosition = pos;
                obj.transform.localRotation = rot;
            }
        }

        /// <summary>
        /// Places a stone FBX model with PBR material override at the given position.
        /// Handles both prefab and raw FBX instantiation.
        /// </summary>
        static void PlaceStone(GameObject model, Material mat, Transform parent, Vector3 pos, Quaternion rot, float scale)
        {
            if (model == null) return;
            var obj = PrefabUtility.InstantiatePrefab(model) as GameObject;
            if (obj == null) obj = GameObject.Instantiate(model);
            if (obj != null) {
                obj.name = "Stone_Decor";
                obj.transform.SetParent(parent);
                obj.transform.localPosition = pos;
                obj.transform.localRotation = rot;
                obj.transform.localScale = Vector3.one * scale;
                if (mat != null) {
                    foreach (var r in obj.GetComponentsInChildren<Renderer>()) {
                        r.sharedMaterial = mat;
                    }
                }
            }
        }

        /// <summary>
        /// Deterministically picks an element from an array based on index (cycles via modulo).
        /// Returns default(T) if the array is null or empty.
        /// </summary>
        static T Pick<T>(T[] arr, int idx)
        {
            if (arr == null || arr.Length == 0) return default;
            return arr[idx % arr.Length];
        }

        // ═══════════════════════════════════════════════════════════════════
        // DECORATIVE ELEMENTS (Fallback)
        // ═══════════════════════════════════════════════════════════════════
        static void Plant(Transform p, Vector3 pos, float sc, Material pot, Material leaf, Material leafD)
        {
            var pl = new GameObject("Plant");
            pl.transform.SetParent(p); pl.transform.localPosition = pos;
            float pH = .35f*sc, pW = .3f*sc;
            Prim("Pot", PrimitiveType.Cylinder, pl.transform, V(0,pH/2,0), V(pW,pH/2,pW), pot);
            Prim("Rim", PrimitiveType.Cylinder, pl.transform, V(0,pH,0), V(pW+.05f*sc,.02f,pW+.05f*sc), pot);
            Prim("Dirt", PrimitiveType.Cylinder, pl.transform, V(0,pH-.01f,0), V(pW-.02f,.01f,pW-.02f),
                Lit(new Color(.25f,.15f,.08f)));
            float fb = pH + .1f*sc;
            Prim("L1", PrimitiveType.Sphere, pl.transform, V(0,fb+.25f*sc,0), V(.5f*sc,.5f*sc,.5f*sc), leaf);
            Prim("L2", PrimitiveType.Sphere, pl.transform, V(.08f*sc,fb+.5f*sc,.05f*sc), V(.4f*sc,.45f*sc,.4f*sc), leafD);
            Prim("L3", PrimitiveType.Sphere, pl.transform, V(-.05f*sc,fb+.7f*sc,-.03f*sc), V(.3f*sc,.35f*sc,.3f*sc), leaf);
        }

        static GameObject MakeFloatingText(Transform parent, string text, Vector3 pos,
            Quaternion rot, int fontSize, Color color, FontStyles style, int canvasW, int canvasH)
        {
            var canvas = MakeWorldCanvas(parent, pos, rot, canvasW, canvasH);
            AddTMP(canvas, "Text", fontSize, color, TextAlignmentOptions.Center, style,
                canvasW - 100, canvasH - 20, Vector3.zero);
            canvas.GetComponentInChildren<TextMeshProUGUI>().text = text;
            return canvas.gameObject;
        }

        // ═══════════════════════════════════════════════════════════════════
        // UTILITIES
        // ═══════════════════════════════════════════════════════════════════
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 V3 => Vector3.zero;

        static Transform MakeWorldCanvas(Transform parent, Vector3 pos, Quaternion rot, int w, int h)
        {
            var obj = new GameObject("Canvas");
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            obj.transform.localRotation = rot;
            var c = obj.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            var rt = obj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(w, h);
            rt.localScale = V(.001f, .001f, .001f);
            return obj.transform;
        }

        static TextMeshProUGUI AddTMP(Transform canvas, string name, int size, Color col,
            TextAlignmentOptions align, FontStyles style, int w, int h, Vector3 pos)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(canvas, false);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = size; tmp.color = col;
            tmp.alignment = align; tmp.fontStyle = style;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.rectTransform.sizeDelta = new Vector2(w, h);
            tmp.rectTransform.localPosition = pos;
            return tmp;
        }

        static Light PtLight(Transform p, Vector3 pos, float range, float intensity)
        {
            var obj = new GameObject("Light");
            obj.transform.SetParent(p); obj.transform.localPosition = pos;
            var l = obj.AddComponent<Light>();
            l.type = LightType.Point; l.range = range; l.intensity = intensity;
            l.color = new Color(1,.98f,.94f); l.shadows = LightShadows.None;
            return l;
        }

        static Material Lit(Color c, float smooth = 0, float metal = 0)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.color = c; m.SetFloat("_Smoothness", smooth);
            if (metal > 0) m.SetFloat("_Metallic", metal);
            return m;
        }

        static Material Emissive(Color c, float intensity)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.color = c; m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * intensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return m;
        }

        static GameObject Prim(string name, PrimitiveType type, Transform parent,
            Vector3 pos, Vector3 scale, Material mat)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = mat;
            return obj;
        }
    }
}
