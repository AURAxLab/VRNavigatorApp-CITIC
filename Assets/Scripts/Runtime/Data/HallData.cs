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
    /// Defines a hall (room) in the virtual gallery.
    /// Each hall contains a subset of events organized by theme or era.
    /// </summary>
    [Serializable]
    public class HallData
    {
        [Header("Identity")]
        [Tooltip("Unique identifier for the hall")]
        public string hallId;

        [Tooltip("Nombre de la sala (ej: 'Orígenes: La ECCI')")]
        public string displayName;

        [TextArea(2, 4)]
        [Tooltip("Brief description shown at the hall entrance")]
        public string entranceDescription;

        [Header("Theme")]
        [Tooltip("Era or time period this hall covers (e.g., '1940-1960')")]
        public string eraPeriod;

        [Tooltip("Hex color for the hall's accent lighting and UI elements")]
        public string accentColor = "#D4AF37";

        [Tooltip("Ambient audio loop path for this hall")]
        public string ambientAudioPath;

        [Header("Layout")]
        [Tooltip("Room dimensions in meters (x=width, y=height, z=depth)")]
        public Vector3 roomDimensions = new Vector3(12f, 4f, 20f);

        [Tooltip("Number of display positions on the left wall")]
        public int leftWallSlots = 4;

        [Tooltip("Number of display positions on the right wall")]
        public int rightWallSlots = 4;

        [Tooltip("Whether the end wall has a featured/large display")]
        public bool hasEndWallFeature = true;

        [Tooltip("Spacing between frames in meters")]
        public float frameSpacing = 3.5f;

        [Tooltip("Height of frame centers from floor in meters")]
        public float frameHeight = 1.6f;

        [Header("Connections")]
        [Tooltip("Hall ID of the next hall (for linear navigation)")]
        public string nextHallId;

        [Tooltip("Hall ID of the previous hall")]
        public string previousHallId;

        [Tooltip("Position offset for the door/portal to the next hall")]
        public Vector3 exitPortalOffset = new Vector3(0f, 0f, 1f);
    }
}
