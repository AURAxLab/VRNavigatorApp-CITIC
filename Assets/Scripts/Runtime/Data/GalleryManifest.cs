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
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VRNavigator.Data
{
    /// <summary>
    /// Top-level gallery manifest containing all halls and events.
    /// This is the single source of truth for gallery content.
    /// Can be loaded from JSON (StreamingAssets) or authored as a ScriptableObject.
    /// </summary>
    [CreateAssetMenu(fileName = "GalleryManifest", menuName = "VR Navigator/Gallery Manifest")]
    public class GalleryManifest : ScriptableObject
    {
        [Header("Información de la Galería")]
        [Tooltip("Nombre de la galería/exhibición")]
        public string galleryTitle = "Historia del CITIC y la ECCI";

        [Tooltip("Nombre de la institución")]
        public string institutionName = "CITIC — ECCI, Universidad de Costa Rica";

        [Tooltip("Código de idioma")]
        public string primaryLanguage = "es";

        [Header("Content")]
        public List<HallData> halls = new List<HallData>();
        public List<EventData> events = new List<EventData>();

        [Header("Gallery Settings")]
        [Tooltip("Default locomotion mode: 0=Teleport, 1=Smooth, 2=Both")]
        public int defaultLocomotionMode = 0;

        [Tooltip("Enable hand tracking in addition to controllers")]
        public bool enableHandTracking = true;

        [Tooltip("Global ambient volume (0-1)")]
        [Range(0f, 1f)]
        public float ambientVolume = 0.3f;

        /// <summary>
        /// Get all events assigned to a specific hall, ordered by position.
        /// </summary>
        public List<EventData> GetEventsForHall(string hallId)
        {
            return events
                .Where(e => e.hallId == hallId)
                .OrderBy(e => e.wallSide)
                .ThenBy(e => e.positionIndex)
                .ToList();
        }

        /// <summary>
        /// Get a specific event by its unique ID.
        /// </summary>
        public EventData GetEventById(string eventId)
        {
            return events.FirstOrDefault(e => e.eventId == eventId);
        }

        /// <summary>
        /// Get the first hall (entry point of the gallery).
        /// </summary>
        public HallData GetEntryHall()
        {
            return halls.FirstOrDefault(h => string.IsNullOrEmpty(h.previousHallId))
                   ?? halls.FirstOrDefault();
        }

        /// <summary>
        /// Creates a GalleryManifest from a JSON string.
        /// Used by the data-driven pipeline to load content at runtime.
        /// </summary>
        public static GalleryManifest CreateFromJson(string json)
        {
            var manifest = CreateInstance<GalleryManifest>();
            JsonUtility.FromJsonOverwrite(json, manifest);
            return manifest;
        }
    }
}
