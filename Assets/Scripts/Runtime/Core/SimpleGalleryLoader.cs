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
using VRNavigator.Data;

namespace VRNavigator.Core
{
    /// <summary>
    /// Ultra-simple gallery loader. No singleton, no DontDestroyOnLoad, no scene destruction.
    /// Just loads the manifest and populates existing EventFrame objects with images and text.
    /// </summary>
    public class SimpleGalleryLoader : MonoBehaviour
    {
        [SerializeField] private string jsonManifestPath = "EventContent/gallery_manifest.json";

        private IEnumerator Start()
        {
            // Wait for everything else to initialize
            yield return new WaitForSeconds(1f);

            Debug.Log("[SimpleGalleryLoader] Starting gallery load...");

            // 1. Load manifest from disk (no yield needed for desktop)
            string fullPath = Path.Combine(Application.streamingAssetsPath, jsonManifestPath);
            GalleryManifest manifest = null;

            if (File.Exists(fullPath))
            {
                string json = File.ReadAllText(fullPath);
                manifest = GalleryManifest.CreateFromJson(json);
            }

            if (manifest == null)
            {
                Debug.LogError("[SimpleGalleryLoader] Could not load manifest from: " + fullPath);
                yield break;
            }

            Debug.Log($"[SimpleGalleryLoader] Loaded {manifest.events.Count} events.");

            // 2. Initialize frames one at a time
            int loaded = 0;
            foreach (var evt in manifest.events)
            {
                yield return new WaitForSeconds(0.3f);

                GameObject frameObj = GameObject.Find($"EventFrame_{evt.eventId}");
                if (frameObj == null)
                {
                    Debug.LogWarning($"[SimpleGalleryLoader] Frame not found: EventFrame_{evt.eventId}");
                    continue;
                }

                var display = frameObj.GetComponent<EventDisplay>();
                if (display == null)
                {
                    Debug.LogWarning($"[SimpleGalleryLoader] No EventDisplay on: {frameObj.name}");
                    continue;
                }

                // [Fix] Fix frame blocking the hallway
                if (Mathf.Abs(frameObj.transform.position.x) < 1.0f && frameObj.transform.position.z > 5.0f)
                {
                    Debug.Log($"[SimpleGalleryLoader] Moving blocking frame {evt.eventId} out of the path!");
                    frameObj.transform.position += new Vector3(2.5f, 0, 0); // Move to the right wall
                    frameObj.transform.rotation = Quaternion.Euler(0, -90, 0); // Face inward
                }

                display.Initialize(evt);
                loaded++;
                Debug.Log($"[SimpleGalleryLoader] [{loaded}] Loaded: {evt.title}");
            }

            // [Fix] Procedural Decorations
            GenerateDecorations();

            Debug.Log($"[SimpleGalleryLoader] Done! {loaded}/{manifest.events.Count} frames initialized.");
        }

        private void GenerateDecorations()
        {
            Debug.Log("[SimpleGalleryLoader] Generating procedural decorations...");
            
            GameObject plantPrefab = Resources.Load<GameObject>("Decorations/Plant_Prefab");
            GameObject benchPrefab = Resources.Load<GameObject>("Decorations/Bench_Prefab");

            Material woodMat = null;
            Material leafMat = null;
            Material potMat = null;

            if (plantPrefab == null || benchPrefab == null)
            {
                woodMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                woodMat.color = new Color(0.4f, 0.2f, 0.1f);
                leafMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                leafMat.color = new Color(0.1f, 0.6f, 0.2f);
                potMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                potMat.color = new Color(0.8f, 0.8f, 0.8f);
            }

            // Spawn pairs of plants and occasional benches down the hall
            for (float z = 3f; z < 20f; z += 5f)
            {
                // Left Wall Plant
                CreatePlant(new Vector3(-2.8f, 0, z), plantPrefab, potMat, leafMat);
                // Right Wall Plant
                CreatePlant(new Vector3(2.8f, 0, z + 2.5f), plantPrefab, potMat, leafMat);

                // Bench every 10 meters
                if (z % 10 == 3f)
                {
                    CreateBench(new Vector3(-2.6f, 0.4f, z + 2.5f), benchPrefab, woodMat);
                }
            }
        }

        private void CreatePlant(Vector3 pos, GameObject prefab, Material potMat, Material leafMat)
        {
            if (prefab != null)
            {
                var p = Instantiate(prefab, pos, Quaternion.identity);
                p.name = "Deco_Plant_Custom";
                return;
            }

            var pot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pot.name = "Deco_Pot";
            pot.gameObject.layer = 0;
            pot.transform.position = pos + new Vector3(0, 0.3f, 0);
            pot.transform.localScale = new Vector3(0.5f, 0.3f, 0.5f);
            pot.GetComponent<Renderer>().material = potMat;

            var leaves = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            leaves.name = "Deco_Leaves";
            leaves.gameObject.layer = 0;
            leaves.transform.position = pos + new Vector3(0, 1.0f, 0);
            leaves.transform.localScale = new Vector3(0.8f, 1.2f, 0.8f);
            leaves.GetComponent<Renderer>().material = leafMat;
            
            leaves.transform.SetParent(pot.transform);
        }

        private void CreateBench(Vector3 pos, GameObject prefab, Material woodMat)
        {
            if (prefab != null)
            {
                var b = Instantiate(prefab, pos, Quaternion.identity);
                b.name = "Deco_Bench_Custom";
                return;
            }

            var bench = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bench.name = "Deco_Bench";
            bench.gameObject.layer = 0;
            bench.transform.position = pos;
            bench.transform.localScale = new Vector3(0.6f, 0.1f, 1.8f);
            bench.GetComponent<Renderer>().material = woodMat;
            
            var leg1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leg1.transform.position = pos + new Vector3(0, -0.2f, -0.8f);
            leg1.transform.localScale = new Vector3(0.5f, 0.4f, 0.1f);
            leg1.GetComponent<Renderer>().material = woodMat;
            leg1.transform.SetParent(bench.transform);

            var leg2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leg2.transform.position = pos + new Vector3(0, -0.2f, 0.8f);
            leg2.transform.localScale = new Vector3(0.5f, 0.4f, 0.1f);
            leg2.GetComponent<Renderer>().material = woodMat;
            leg2.transform.SetParent(bench.transform);
        }
    }
}
