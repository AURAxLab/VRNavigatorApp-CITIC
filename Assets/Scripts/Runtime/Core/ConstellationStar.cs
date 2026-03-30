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

namespace VRNavigator.Core
{
    [RequireComponent(typeof(Renderer))]
    public class ConstellationStar : MonoBehaviour
    {
        public string eventId;

        private void Start()
        {
            if (string.IsNullOrEmpty(eventId) && gameObject.name.StartsWith("Star_"))
            {
                eventId = gameObject.name.Substring(5);
            }

            if (!string.IsNullOrEmpty(eventId))
            {
                ConstellationManager.RegisterStar(eventId, GetComponent<Renderer>());
            }
        }
    }
}
