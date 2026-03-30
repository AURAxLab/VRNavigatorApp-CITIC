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
    /// <summary>
    /// Placeholder manager for the future OVARP Agent integration.
    /// Spawns a visual representation of the agent at defined locations.
    /// Manages the visual voice feedback HUD.
    /// </summary>
    public class AgentManager : MonoBehaviour
    {
        [Header("Agent Settings")]
        [Tooltip("The actual Agent prefab from OVARP when ready. Currently uses a fallback sphere.")]
        public GameObject agentPrefab;

        [Header("Spawn Locations")]
        public Transform lobbySpawnPoint;
        public Transform finalHallSpawnPoint;

        [Header("UI Feedback")]
        public UI.VoiceInputHUD voiceHUDPrefab;

        private GameObject _lobbyAgent;
        private GameObject _endAgent;

        private void Start()
        {
            // Spawn HUD
            if (voiceHUDPrefab != null)
            {
                var hud = Instantiate(voiceHUDPrefab.gameObject);
                hud.name = "Agent_VoiceHUD";
                
                // Attach UI to the center-bottom of the camera view
                if (Camera.main != null)
                {
                    hud.transform.SetParent(Camera.main.transform, false);
                    hud.transform.localPosition = new Vector3(0, -0.4f, 1f); // 1 meter in front, 40cm down
                    hud.transform.localRotation = Quaternion.identity;
                }
            }

            // Spawn Agents
            if (lobbySpawnPoint != null)
            {
                _lobbyAgent = InstantiateAgent(lobbySpawnPoint);
                _lobbyAgent.name = "OVARP_Agent_Lobby";
                Debug.Log("[AgentManager] Spawned agent in Lobby.");
            }

            if (finalHallSpawnPoint != null)
            {
                _endAgent = InstantiateAgent(finalHallSpawnPoint);
                _endAgent.name = "OVARP_Agent_Finale";
                Debug.Log("[AgentManager] Spawned agent in Final Hall.");
            }
        }

        private GameObject InstantiateAgent(Transform spawnPoint)
        {
            GameObject agent;

            if (agentPrefab != null)
            {
                agent = Instantiate(agentPrefab, spawnPoint.position, spawnPoint.rotation);
            }
            else
            {
                // Fallback Representation (Floating glowing orb)
                agent = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(agent.GetComponent<Collider>());
                agent.transform.position = spawnPoint.position;
                agent.transform.rotation = spawnPoint.rotation;
                agent.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);

                // Add a glowing material to make it look "smart"
                var renderer = agent.GetComponent<Renderer>();
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = new Color(0.2f, 0.8f, 1f);
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", mat.color * 2f);
                renderer.sharedMaterial = mat;

                // Simple bobbing script
                var bobber = agent.AddComponent<OrbBobber>();
                bobber.startY = agent.transform.position.y;
            }

            return agent;
        }

        // Extremely simple internal script for agent idle animation
        private class OrbBobber : MonoBehaviour
        {
            public float startY;
            private void Update()
            {
                transform.position = new Vector3(
                    transform.position.x,
                    startY + Mathf.Sin(Time.time * 2f) * 0.1f,
                    transform.position.z
                );
                transform.Rotate(0, 30f * Time.deltaTime, 0);
            }
        }
    }
}
