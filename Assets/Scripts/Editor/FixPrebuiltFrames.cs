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
using VRNavigator.Core;
using UnityEngine.UI;
using TMPro;
using System.Reflection;

namespace VRNavigator.Editor
{
    public class FixPrebuiltFrames : EditorWindow
    {
        [MenuItem("VR Navigator/🪄 Arreglar Marcos Generados (Auto)", false, 50)]
        public static void FixFrames()
        {
            GameObject[] allObjects = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            int fixedCount = 0;

            foreach (var go in allObjects)
            {
                if (go.name.StartsWith("Frame_") || go.name.StartsWith("EventFrame_"))
                {
                    Transform imageSurface = go.transform.Find("ImageSurface");
                    Transform plaque = go.transform.Find("Plaque");
                    
                    if (imageSurface == null || plaque == null) continue;

                    var display = go.GetComponent<EventDisplay>();
                    if (display == null)
                    {
                        display = go.AddComponent<EventDisplay>();
                    }

                    SerializedObject so = new SerializedObject(display);

                    // 1. Enlazar ImageRenderer
                    so.FindProperty("imageRenderer").objectReferenceValue = imageSurface.GetComponent<Renderer>();

                    // 2. Crear TextMeshPro y Canvas si no existen
                    Canvas canvas = plaque.GetComponentInChildren<Canvas>();
                    if (canvas == null)
                    {
                        GameObject canvasObj = new GameObject("PlaqueCanvas");
                        canvasObj.transform.SetParent(plaque);
                        canvasObj.transform.localPosition = new Vector3(0, 0, -0.011f);
                        canvasObj.transform.localRotation = Quaternion.Euler(0, 180, 0); // Texto hacia afuera
                        
                        canvas = canvasObj.AddComponent<Canvas>();
                        canvas.renderMode = RenderMode.WorldSpace;
                        RectTransform rt = canvas.GetComponent<RectTransform>();
                        rt.sizeDelta = new Vector2(800, 150);
                        rt.localScale = new Vector3(0.001f, 0.001f, 0.001f);

                        // Título
                        GameObject titleObj = new GameObject("TitleText");
                        titleObj.transform.SetParent(canvas.transform, false);
                        var titleText = titleObj.AddComponent<TextMeshProUGUI>();
                        titleText.fontSize = 40;
                        titleText.color = Color.black;
                        titleText.alignment = TextAlignmentOptions.Center;
                        titleText.fontStyle = FontStyles.Bold;
                        titleText.textWrappingMode = TextWrappingModes.Normal;
                        titleText.rectTransform.sizeDelta = new Vector2(750, 100);
                        titleText.rectTransform.localPosition = new Vector3(0, 15, 0);

                        // Fecha
                        GameObject dateObj = new GameObject("DateText");
                        dateObj.transform.SetParent(canvas.transform, false);
                        var dateText = dateObj.AddComponent<TextMeshProUGUI>();
                        dateText.fontSize = 30;
                        dateText.color = new Color(0.2f, 0.2f, 0.2f);
                        dateText.alignment = TextAlignmentOptions.Center;
                        dateText.rectTransform.sizeDelta = new Vector2(750, 50);
                        dateText.rectTransform.localPosition = new Vector3(0, -35, 0);

                        so.FindProperty("titleText").objectReferenceValue = titleText;
                        so.FindProperty("dateText").objectReferenceValue = dateText;
                    }

                    // 3. Crear AudioSource para Narration
                    AudioSource narrationObj = go.GetComponentInChildren<AudioSource>();
                    if (narrationObj == null)
                    {
                        narrationObj = go.AddComponent<AudioSource>();
                        narrationObj.playOnAwake = false;
                        narrationObj.spatialBlend = 1.0f; // 3D sound
                    }
                    so.FindProperty("narrationAudioSource").objectReferenceValue = narrationObj;

                    so.ApplyModifiedProperties();
                    fixedCount++;
                }
            }

            Debug.Log($"[FixPrebuiltFrames] Magia aplicada: {fixedCount} marcos arreglados con texto e imágenes listos.");
            EditorUtility.DisplayDialog("Éxito", $"Se arreglaron {fixedCount} marcos en la galería.\n\nYa tienen el EventDisplay, la placa de texto, y la conexión a la imagen.\n\n¡Dale Play para probar!", "OK");
        }
    }
}
