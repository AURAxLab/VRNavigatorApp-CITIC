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
using UnityEngine;

namespace VRNavigator.Data
{
    /// <summary>
    /// Represents a single historical event displayed in the gallery.
    /// Can be populated from JSON manifests or ScriptableObject assets.
    /// </summary>
    [Serializable]
    public class EventData
    {
        [Header("Identity")]
        [Tooltip("Unique identifier for this event (used for lookups and save state)")]
        public string eventId;

        [Tooltip("Título del evento")]
        public string title;

        [Header("Content")]
        [Tooltip("Year or date string (e.g., '1940', 'Marzo 1941')")]
        public string dateDisplay;

        [Tooltip("Sortable year for timeline ordering")]
        public int year;

        [TextArea(3, 8)]
        [Tooltip("Descripción completa del evento")]
        public string description;

        [TextArea(2, 4)]
        [Tooltip("Brief one-line summary for the plaque")]
        public string summary;

        [Header("Media References")]
        [Tooltip("Type of primary media: 'photo', 'illustration', or 'video'")]
        public string mediaType = "photo";

        [Tooltip("Path to the main illustration/photo (relative to StreamingAssets/EventContent/)")]
        public string imagePath;

        [Tooltip("Additional image paths for slideshow display")]
        public string[] additionalImages;

        [Tooltip("Path to video file for video-type events (relative to StreamingAssets/EventContent/)")]
        public string videoPath;

        [Tooltip("Auto-play video when user approaches the frame")]
        public bool videoAutoplay;

        [Tooltip("Loop the video continuously")]
        public bool videoLoop;

        [Tooltip("Path to TTS voiceover audio (relative to StreamingAssets/EventContent/voiceovers/)")]
        public string voiceoverPath;

        [Tooltip("Path to narration audio clip (relative to StreamingAssets/EventContent/)")]
        public string narrationAudioPath;

        [Tooltip("Path to ambient/background audio for this event's section")]
        public string ambientAudioPath;

        [Header("Gallery Placement")]
        [Tooltip("Which hall/room this event belongs to")]
        public string hallId;

        [Tooltip("Position index within the hall (0 = first on the left wall, etc.)")]
        public int positionIndex;

        [Tooltip("Wall side: 0=Left, 1=Right, 2=Center/End wall")]
        public int wallSide;

        [Header("Metadata")]
        [Tooltip("Tags for filtering/categorization")]
        public string[] tags;

        [Tooltip("Source/credit for the imagery")]
        public string imageCredit;

        [Tooltip("Whether this event has been visited by the user")]
        [NonSerialized]
        public bool hasBeenVisited;

        /// <summary>
        /// Returns a formatted display date with title.
        /// </summary>
        public string GetFormattedHeader()
        {
            return string.IsNullOrEmpty(dateDisplay)
                ? title
                : $"{dateDisplay} — {title}";
        }
    }
}
