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
using System.IO;

namespace VRNavigator.Editor
{
    public class AssetArtisanGenerator : EditorWindow
    {
        [MenuItem("VR Navigator/🎨 Art Artisan/Generar Props Básicos")]
        public static void GenerateProps()
        {
            string dir = "Assets/Resources/Decorations";
            string matDir = "Assets/Resources/Decorations/Materials";
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            if (!Directory.Exists(matDir))
            {
                Directory.CreateDirectory(matDir);
            }
            AssetDatabase.Refresh();

            GeneratePlantPrefab(dir);
            GenerateBenchPrefab(dir);
            GenerateTrashBinPrefab(dir);
            GeneratePedestalPrefab(dir);
            GenerateStanchionPrefab(dir);
            GenerateWallLampPrefab(dir);
            GeneratePlanterPrefab(dir);
            GenerateUCRSignPrefab(dir);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Asset Artisan] ✅ Props generados exitosamente en " + dir);
        }

        private static void GeneratePlantPrefab(string dir)
        {
            GameObject root = new GameObject("Plant_Prefab");
            string matDir = dir + "/Materials";

            // Materials — saved as separate assets to prevent magenta at runtime
            Material potMat = SaveMat(matDir, "Plant_Pot", new Color(0.85f, 0.85f, 0.82f), 0.6f);
            Material dirtMat = SaveMat(matDir, "Plant_Dirt", new Color(0.15f, 0.1f, 0.05f), 0f);
            Material leafMat = SaveMat(matDir, "Plant_Leaf", new Color(0.18f, 0.45f, 0.25f), 0.1f);
            Material leafDarkMat = SaveMat(matDir, "Plant_LeafDark", new Color(0.12f, 0.35f, 0.18f), 0.1f);

            // Maceta
            GameObject pot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pot.name = "Pot";
            pot.transform.SetParent(root.transform);
            pot.transform.localPosition = new Vector3(0, 0.3f, 0);
            pot.transform.localScale = new Vector3(0.5f, 0.3f, 0.5f);
            pot.GetComponent<Renderer>().sharedMaterial = potMat;
            DestroyImmediate(pot.GetComponent<Collider>());

            // Borde Maceta
            GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rim.name = "Rim";
            rim.transform.SetParent(root.transform);
            rim.transform.localPosition = new Vector3(0, 0.6f, 0);
            rim.transform.localScale = new Vector3(0.55f, 0.03f, 0.55f);
            rim.GetComponent<Renderer>().sharedMaterial = potMat;
            DestroyImmediate(rim.GetComponent<Collider>());

            // Tierra
            GameObject dirt = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            dirt.name = "Dirt";
            dirt.transform.SetParent(root.transform);
            dirt.transform.localPosition = new Vector3(0, 0.58f, 0);
            dirt.transform.localScale = new Vector3(0.48f, 0.01f, 0.48f);
            dirt.GetComponent<Renderer>().sharedMaterial = dirtMat;
            DestroyImmediate(dirt.GetComponent<Collider>());

            // Follaje procedimental
            CreateLeaf(root.transform, new Vector3(0, 0.8f, 0), new Vector3(0.5f, 0.6f, 0.5f), leafMat);
            CreateLeaf(root.transform, new Vector3(0.1f, 1.1f, -0.1f), new Vector3(0.4f, 0.5f, 0.4f), leafDarkMat);
            CreateLeaf(root.transform, new Vector3(-0.15f, 1.0f, 0.15f), new Vector3(0.45f, 0.55f, 0.45f), leafMat);
            CreateLeaf(root.transform, new Vector3(0.2f, 0.9f, 0.2f), new Vector3(0.35f, 0.45f, 0.35f), leafDarkMat);
            CreateLeaf(root.transform, new Vector3(-0.2f, 0.95f, -0.2f), new Vector3(0.35f, 0.45f, 0.35f), leafMat);

            string path = $"{dir}/Plant_Prefab.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            DestroyImmediate(root);
        }

        private static void CreateLeaf(Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            leaf.name = "LeafCluster";
            leaf.transform.SetParent(parent);
            leaf.transform.localPosition = pos;
            leaf.transform.localScale = scale;
            leaf.GetComponent<Renderer>().sharedMaterial = mat;
            DestroyImmediate(leaf.GetComponent<Collider>());
        }

        private static void GenerateBenchPrefab(string dir)
        {
            GameObject root = new GameObject("Bench_Prefab");

            // Materials
            string matDir = dir + "/Materials";
            Material woodMat = SaveMat(matDir, "Bench_Wood", new Color(0.6f, 0.35f, 0.15f), 0.4f);
            Material metalMat = SaveMat(matDir, "Bench_Metal", new Color(0.2f, 0.2f, 0.25f), 0.7f, 0.8f);

            // Tablones
            CreateBenchPart(root.transform, "SeatFront", new Vector3(0, 0.45f, 0.15f), new Vector3(2.0f, 0.08f, 0.28f), woodMat);
            CreateBenchPart(root.transform, "SeatBack", new Vector3(0, 0.45f, -0.15f), new Vector3(2.0f, 0.08f, 0.28f), woodMat);

            // Estructura (Patas)
            CreateBenchPart(root.transform, "LegLeft", new Vector3(-0.8f, 0.22f, 0), new Vector3(0.08f, 0.44f, 0.55f), metalMat);
            CreateBenchPart(root.transform, "LegRight", new Vector3(0.8f, 0.22f, 0), new Vector3(0.08f, 0.44f, 0.55f), metalMat);

            // Base
            CreateBenchPart(root.transform, "BaseLeft", new Vector3(-0.8f, 0.02f, 0), new Vector3(0.08f, 0.04f, 0.65f), metalMat);
            CreateBenchPart(root.transform, "BaseRight", new Vector3(0.8f, 0.02f, 0), new Vector3(0.08f, 0.04f, 0.65f), metalMat);
            
            // Travesaño
            CreateBenchPart(root.transform, "Crossbar", new Vector3(0, 0.35f, 0), new Vector3(1.6f, 0.04f, 0.04f), metalMat);

            // Colisionador global para sentarse o apoyarse
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.25f, 0);
            col.size = new Vector3(2.0f, 0.5f, 0.6f);

            string path = $"{dir}/Bench_Prefab.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            DestroyImmediate(root);
        }

        private static void CreateBenchPart(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent);
            part.transform.localPosition = pos;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = mat;
            DestroyImmediate(part.GetComponent<Collider>());
        }

        private static void GenerateTrashBinPrefab(string dir)
        {
            GameObject root = new GameObject("TrashBin_Prefab");
            string matDir = dir + "/Materials";
            Material metalMat = SaveMat(matDir, "Trash_Metal", new Color(0.2f, 0.2f, 0.25f), 0.6f, 0.7f);
            Material blueBand = SaveMat(matDir, "Trash_Band", new Color(0.1f, 0.5f, 0.8f), 0.4f);
            Material blackHole = SaveMat(matDir, "Trash_Hole", Color.black, 0f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Body"; body.transform.SetParent(root.transform);
            body.transform.localPosition = new Vector3(0, 0.4f, 0); body.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
            body.GetComponent<Renderer>().sharedMaterial = metalMat;
            DestroyImmediate(body.GetComponent<Collider>());

            var band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            band.name = "Band"; band.transform.SetParent(root.transform);
            band.transform.localPosition = new Vector3(0, 0.6f, 0); band.transform.localScale = new Vector3(0.41f, 0.05f, 0.41f);
            band.GetComponent<Renderer>().sharedMaterial = blueBand;
            DestroyImmediate(band.GetComponent<Collider>());

            var hole = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hole.name = "Hole"; hole.transform.SetParent(root.transform);
            hole.transform.localPosition = new Vector3(0, 0.78f, 0); hole.transform.localScale = new Vector3(0.35f, 0.05f, 0.35f);
            hole.GetComponent<Renderer>().sharedMaterial = blackHole;
            DestroyImmediate(hole.GetComponent<Collider>());

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.4f, 0); col.size = new Vector3(0.4f, 0.8f, 0.4f);

            PrefabUtility.SaveAsPrefabAsset(root, $"{dir}/TrashBin_Prefab.prefab");
            DestroyImmediate(root);
        }

        private static void GeneratePedestalPrefab(string dir)
        {
            GameObject root = new GameObject("Pedestal_Prefab");
            string matDir = dir + "/Materials";
            Material woodMat = SaveMat(matDir, "Pedestal_Body", new Color(0.1f, 0.1f, 0.12f), 0.8f);
            Material baseMat = SaveMat(matDir, "Pedestal_Gold", new Color(0.8f, 0.6f, 0.1f), 0.8f, 0.9f);

            // Glass material needs special handling for transparency
            Material glassMat = SaveMat(matDir, "Pedestal_Glass", new Color(0.7f, 0.9f, 1f, 0.2f), 0.95f, 0.1f);
            glassMat.SetFloat("_Surface", 1); // Transparent
            glassMat.renderQueue = 3000;
            EditorUtility.SetDirty(glassMat);

            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillar.transform.SetParent(root.transform); pillar.transform.localPosition = new Vector3(0, 0.5f, 0);
            pillar.transform.localScale = new Vector3(0.6f, 1f, 0.6f);
            pillar.GetComponent<Renderer>().sharedMaterial = woodMat;
            DestroyImmediate(pillar.GetComponent<Collider>());

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ring.transform.SetParent(root.transform); ring.transform.localPosition = new Vector3(0, 0.02f, 0);
            ring.transform.localScale = new Vector3(0.65f, 0.04f, 0.65f);
            ring.GetComponent<Renderer>().sharedMaterial = baseMat;
            DestroyImmediate(ring.GetComponent<Collider>());

            var topGlass = GameObject.CreatePrimitive(PrimitiveType.Cube);
            topGlass.transform.SetParent(root.transform); topGlass.transform.localPosition = new Vector3(0, 1.25f, 0);
            topGlass.transform.localScale = new Vector3(0.55f, 0.5f, 0.55f);
            topGlass.GetComponent<Renderer>().sharedMaterial = glassMat;
            DestroyImmediate(topGlass.GetComponent<Collider>());
            
            // Decorative floating orb inside glass
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.transform.SetParent(root.transform); orb.transform.localPosition = new Vector3(0, 1.25f, 0);
            orb.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f);
            orb.GetComponent<Renderer>().sharedMaterial = baseMat;
            DestroyImmediate(orb.GetComponent<Collider>());

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.75f, 0); col.size = new Vector3(0.65f, 1.5f, 0.65f);

            PrefabUtility.SaveAsPrefabAsset(root, $"{dir}/Pedestal_Prefab.prefab");
            DestroyImmediate(root);
        }

        private static void GenerateStanchionPrefab(string dir)
        {
            GameObject root = new GameObject("Stanchion_Prefab");
            string matDir = dir + "/Materials";
            Material chrome = SaveMat(matDir, "Stanchion_Chrome", new Color(0.8f, 0.8f, 0.85f), 0.9f, 1f);
            Material rope = SaveMat(matDir, "Stanchion_Rope", new Color(0.8f, 0.1f, 0.2f), 0.1f);

            var bse = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bse.transform.SetParent(root.transform); bse.transform.localPosition = new Vector3(0, 0.02f, 0);
            bse.transform.localScale = new Vector3(0.3f, 0.02f, 0.3f);
            bse.GetComponent<Renderer>().sharedMaterial = chrome; DestroyImmediate(bse.GetComponent<Collider>());

            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.transform.SetParent(root.transform); pole.transform.localPosition = new Vector3(0, 0.45f, 0);
            pole.transform.localScale = new Vector3(0.04f, 0.45f, 0.04f);
            pole.GetComponent<Renderer>().sharedMaterial = chrome; DestroyImmediate(pole.GetComponent<Collider>());

            var top = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            top.transform.SetParent(root.transform); top.transform.localPosition = new Vector3(0, 0.95f, 0);
            top.transform.localScale = new Vector3(0.08f, 0.08f, 0.08f);
            top.GetComponent<Renderer>().sharedMaterial = chrome; DestroyImmediate(top.GetComponent<Collider>());

            var r1 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            r1.transform.SetParent(root.transform); r1.transform.localPosition = new Vector3(0.5f, 0.8f, 0);
            r1.transform.localScale = new Vector3(0.03f, 0.5f, 0.03f);
            r1.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            r1.GetComponent<Renderer>().sharedMaterial = rope; DestroyImmediate(r1.GetComponent<Collider>());

            var r2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            r2.transform.SetParent(root.transform); r2.transform.localPosition = new Vector3(-0.5f, 0.8f, 0);
            r2.transform.localScale = new Vector3(0.03f, 0.5f, 0.03f);
            r2.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            r2.GetComponent<Renderer>().sharedMaterial = rope; DestroyImmediate(r2.GetComponent<Collider>());

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.5f, 0); col.size = new Vector3(1.0f, 1.0f, 0.3f);
            
            PrefabUtility.SaveAsPrefabAsset(root, $"{dir}/Stanchion_Prefab.prefab");
            DestroyImmediate(root);
        }

        private static void GenerateWallLampPrefab(string dir)
        {
            GameObject root = new GameObject("WallLamp_Prefab");
            string matDir = dir + "/Materials";
            Material darkMat = SaveMat(matDir, "Lamp_Dark", new Color(0.1f, 0.1f, 0.1f), 0.5f);
            Material emMat = SaveEmissiveMat(matDir, "Lamp_Glow", new Color(1f, 0.95f, 0.8f), 2f);

            var core = GameObject.CreatePrimitive(PrimitiveType.Cube);
            core.transform.SetParent(root.transform); core.transform.localPosition = new Vector3(0, 0, 0.05f);
            core.transform.localScale = new Vector3(0.15f, 0.6f, 0.1f);
            core.GetComponent<Renderer>().sharedMaterial = darkMat; DestroyImmediate(core.GetComponent<Collider>());

            var bulb = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bulb.transform.SetParent(root.transform); bulb.transform.localPosition = new Vector3(0, 0, 0.1f);
            bulb.transform.localScale = new Vector3(0.1f, 0.55f, 0.04f);
            bulb.GetComponent<Renderer>().sharedMaterial = emMat; DestroyImmediate(bulb.GetComponent<Collider>());

            PrefabUtility.SaveAsPrefabAsset(root, $"{dir}/WallLamp_Prefab.prefab");
            DestroyImmediate(root);
        }

        private static void GeneratePlanterPrefab(string dir)
        {
            GameObject root = new GameObject("Planter_Prefab");
            string matDir = dir + "/Materials";
            Material concreteMat = SaveMat(matDir, "Planter_Concrete", new Color(0.7f, 0.7f, 0.7f), 0.1f);
            Material dirtMat = SaveMat(matDir, "Planter_Dirt", new Color(0.15f, 0.1f, 0.05f), 0f);
            Material leafMat = SaveMat(matDir, "Planter_Leaf", new Color(0.15f, 0.5f, 0.2f), 0.1f);

            // Concrete Rectangular Box
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetParent(root.transform); box.transform.localPosition = new Vector3(0, 0.3f, 0);
            box.transform.localScale = new Vector3(2.5f, 0.6f, 0.8f);
            box.GetComponent<Renderer>().sharedMaterial = concreteMat;
            
            // Hollow top (visually simulated by dirt quad)
            var dirt = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dirt.transform.SetParent(root.transform); dirt.transform.localPosition = new Vector3(0, 0.61f, 0);
            dirt.transform.localScale = new Vector3(2.4f, 0.02f, 0.7f);
            dirt.GetComponent<Renderer>().sharedMaterial = dirtMat; DestroyImmediate(dirt.GetComponent<Collider>());

            // Plants
            float[] px = { -0.8f, 0f, 0.8f };
            foreach (float x in px) {
                var bush = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bush.transform.SetParent(root.transform); bush.transform.localPosition = new Vector3(x, 1.0f, 0);
                bush.transform.localScale = new Vector3(0.6f, 0.8f, 0.5f);
                bush.GetComponent<Renderer>().sharedMaterial = leafMat;
                DestroyImmediate(bush.GetComponent<Collider>());
            }

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.3f, 0); col.size = new Vector3(2.5f, 0.6f, 0.8f);
            
            PrefabUtility.SaveAsPrefabAsset(root, $"{dir}/Planter_Prefab.prefab");
            DestroyImmediate(root);
        }

        private static void GenerateUCRSignPrefab(string dir)
        {
            GameObject root = new GameObject("UCRSign_Prefab");
            string matDir = dir + "/Materials";

            // UCR Blue/Gold
            Material blueUCR = SaveMat(matDir, "UCR_Blue", new Color(0.0f, 0.35f, 0.65f), 0.8f, 0.4f);
            Material goldUCR = SaveMat(matDir, "UCR_Gold", new Color(0.9f, 0.7f, 0.1f), 0.7f, 0.8f);

            // Letters are mirrored on X so they read "UCR" correctly
            // when the sign is placed with Euler(0,-90,0) facing room center.
            // Make U
            float tk = 0.2f; // thickness
            CreateLetterCube(root.transform, new Vector3(-1.8f, 1.0f, 0), new Vector3(tk, 2.0f, 0.4f), blueUCR);  // Left stick
            CreateLetterCube(root.transform, new Vector3(-0.4f, 1.0f, 0), new Vector3(tk, 2.0f, 0.4f), blueUCR);  // Right stick
            CreateLetterCube(root.transform, new Vector3(-1.1f, 0.1f, 0), new Vector3(1.6f, tk, 0.4f), blueUCR);  // Bottom

            // Make C
            CreateLetterCube(root.transform, new Vector3(0.4f, 1.0f, 0), new Vector3(tk, 2.0f, 0.4f), goldUCR);  // Back
            CreateLetterCube(root.transform, new Vector3(1.0f, 1.9f, 0), new Vector3(1.0f, tk, 0.4f), goldUCR);  // Top
            CreateLetterCube(root.transform, new Vector3(1.0f, 0.1f, 0), new Vector3(1.0f, tk, 0.4f), goldUCR);  // Bottom

            // Make R
            CreateLetterCube(root.transform, new Vector3(2.0f, 1.0f, 0), new Vector3(tk, 2.0f, 0.4f), blueUCR);  // Vertical
            CreateLetterCube(root.transform, new Vector3(2.5f, 1.9f, 0), new Vector3(0.8f, tk, 0.4f), blueUCR);  // Top
            CreateLetterCube(root.transform, new Vector3(2.5f, 1.0f, 0), new Vector3(0.8f, tk, 0.4f), blueUCR);  // Mid
            CreateLetterCube(root.transform, new Vector3(3.0f, 1.45f, 0), new Vector3(tk, 0.9f, 0.4f), blueUCR); // Right loop
            
            // R Diagonal leg (mirrored to face correctly at Y=90 sign rotation)
            var leg = CreateLetterCube(root.transform, new Vector3(-2.7f, 0.45f, 0), new Vector3(tk, 1.1f, 0.4f), blueUCR);
            leg.transform.localRotation = Quaternion.Euler(0, 180, -30f);

            // Base
            var plat = CreateLetterCube(root.transform, new Vector3(-0.6f, -0.1f, 0), new Vector3(6.0f, 0.2f, 1.0f), blueUCR);
            
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0.6f, 1.0f, 0); col.size = new Vector3(6.0f, 2.0f, 1.0f);

            PrefabUtility.SaveAsPrefabAsset(root, $"{dir}/UCRSign_Prefab.prefab");
            DestroyImmediate(root);
        }

        private static GameObject CreateLetterCube(Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.transform.SetParent(parent);
            part.transform.localPosition = pos;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = mat;
            DestroyImmediate(part.GetComponent<Collider>());
            return part;
        }

        /// <summary>
        /// Creates a URP Lit material and saves it as a .mat asset file.
        /// This prevents the magenta "missing shader" issue at runtime,
        /// because inline materials lose their shader reference when the
        /// prefab is loaded in a build or standalone player.
        /// </summary>
        private static Material SaveMat(string matDir, string name, Color color, float smoothness, float metallic = 0f)
        {
            string path = $"{matDir}/{name}.mat";
            // Reuse existing if it exists
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.color = color;
                existing.SetFloat("_Smoothness", smoothness);
                if (metallic > 0) existing.SetFloat("_Metallic", metallic);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.color = color;
            m.SetFloat("_Smoothness", smoothness);
            if (metallic > 0) m.SetFloat("_Metallic", metallic);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Material SaveEmissiveMat(string matDir, string name, Color color, float intensity)
        {
            string path = $"{matDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.color = color;
                existing.EnableKeyword("_EMISSION");
                existing.SetColor("_EmissionColor", color * intensity);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.color = color;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * intensity);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
