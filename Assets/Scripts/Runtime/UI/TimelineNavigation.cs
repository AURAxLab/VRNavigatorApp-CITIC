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
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using VRNavigator.Core;
using VRNavigator.Data;

namespace VRNavigator.UI
{
    /// <summary>
    /// Interactive timeline navigation that lets users jump between events
    /// and halls visually. Rendered as a world-space panel that can be
    /// summoned from the wrist or menu button.
    /// </summary>
    public class TimelineNavigation : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Timeline Visualization")]
        [SerializeField] private RectTransform timelineTrack;
        [SerializeField] private GameObject timelineNodePrefab;
        [SerializeField] private RectTransform nodesContainer;

        [Header("Detail View")]
        [SerializeField] private TextMeshProUGUI selectedTitleText;
        [SerializeField] private TextMeshProUGUI selectedDateText;
        [SerializeField] private TextMeshProUGUI selectedSummaryText;
        [SerializeField] private TextMeshProUGUI selectedHallText;
        [SerializeField] private RawImage selectedThumbnail;
        [SerializeField] private Button navigateButton;
        [SerializeField] private TextMeshProUGUI navigateButtonText;

        [Header("Hall Tabs")]
        [SerializeField] private RectTransform hallTabsContainer;
        [SerializeField] private GameObject hallTabPrefab;

        [Header("Progress")]
        [SerializeField] private TextMeshProUGUI progressText;
        [SerializeField] private Slider progressBar;

        [Header("Layout")]
        [SerializeField] private float nodeSpacing = 80f;
        [SerializeField] private float trackHeight = 4f;
        [SerializeField] private Color visitedColor = new Color(0.18f, 0.8f, 0.44f); // Green
        [SerializeField] private Color unvisitedColor = new Color(0.6f, 0.6f, 0.6f); // Gray
        [SerializeField] private Color selectedColor = new Color(0.83f, 0.69f, 0.22f); // Gold
        [SerializeField] private Color currentHallColor = new Color(0.29f, 0.56f, 0.85f); // Blue

        private List<TimelineNode> _nodes = new List<TimelineNode>();
        private EventData _selectedEvent;
        private bool _isOpen;

        private void Start()
        {
            if (panelRoot != null)
                panelRoot.SetActive(false);

            if (navigateButton != null)
                navigateButton.onClick.AddListener(OnNavigateClicked);
        }

        private void OnEnable()
        {
            if (GalleryManager.Instance != null)
            {
                GalleryManager.Instance.OnGalleryLoaded += BuildTimeline;
                GalleryManager.Instance.OnEventViewed += OnEventViewed;
                GalleryManager.Instance.OnHallEntered += OnHallChanged;
            }
        }

        private void OnDisable()
        {
            if (GalleryManager.Instance != null)
            {
                GalleryManager.Instance.OnGalleryLoaded -= BuildTimeline;
                GalleryManager.Instance.OnEventViewed -= OnEventViewed;
                GalleryManager.Instance.OnHallEntered -= OnHallChanged;
            }
        }

        /// <summary>
        /// Toggle timeline panel visibility.
        /// </summary>
        public void TogglePanel()
        {
            _isOpen = !_isOpen;
            if (panelRoot != null)
                panelRoot.SetActive(_isOpen);

            if (_isOpen)
                RefreshNodeStates();
        }

        /// <summary>
        /// Build the complete timeline from the gallery manifest.
        /// Creates a node for each event, ordered by year.
        /// </summary>
        private void BuildTimeline()
        {
            var manifest = GalleryManager.Instance?.Manifest;
            if (manifest == null) return;

            // Clear existing nodes
            foreach (var node in _nodes)
            {
                if (node.gameObject != null)
                    Destroy(node.gameObject);
            }
            _nodes.Clear();

            // Build hall tabs
            BuildHallTabs(manifest);

            // Get all events sorted by year
            var sortedEvents = manifest.events.OrderBy(e => e.year).ToList();

            // Create timeline nodes
            for (int i = 0; i < sortedEvents.Count; i++)
            {
                var evt = sortedEvents[i];
                var node = CreateTimelineNode(evt, i);
                _nodes.Add(node);
            }

            // Update progress
            UpdateProgress();

            Debug.Log($"[Timeline] Built timeline with {_nodes.Count} nodes");
        }

        /// <summary>
        /// Create a single timeline node for an event.
        /// </summary>
        private TimelineNode CreateTimelineNode(EventData evt, int index)
        {
            if (timelineNodePrefab == null || nodesContainer == null)
                return new TimelineNode { eventData = evt };

            var nodeObj = Instantiate(timelineNodePrefab, nodesContainer);
            var rectTransform = nodeObj.GetComponent<RectTransform>();

            // Position along the timeline track
            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = new Vector2(index * nodeSpacing, 0f);
            }

            // Set year label
            var yearLabel = nodeObj.GetComponentInChildren<TextMeshProUGUI>();
            if (yearLabel != null)
                yearLabel.text = evt.year.ToString();

            // Set node color based on visited state
            var nodeImage = nodeObj.GetComponent<Image>();
            if (nodeImage != null)
                nodeImage.color = evt.hasBeenVisited ? visitedColor : unvisitedColor;

            // Add click handler
            var button = nodeObj.GetComponent<Button>();
            if (button == null)
                button = nodeObj.AddComponent<Button>();

            var capturedEvt = evt;
            button.onClick.AddListener(() => SelectEvent(capturedEvt));

            return new TimelineNode
            {
                eventData = evt,
                gameObject = nodeObj,
                image = nodeImage,
                button = button
            };
        }

        /// <summary>
        /// Build hall filter tabs at the top of the timeline panel.
        /// </summary>
        private void BuildHallTabs(GalleryManifest manifest)
        {
            if (hallTabsContainer == null || hallTabPrefab == null) return;

            // Clear existing tabs
            foreach (Transform child in hallTabsContainer)
                Destroy(child.gameObject);

            // "All" tab
            var allTab = Instantiate(hallTabPrefab, hallTabsContainer);
            var allText = allTab.GetComponentInChildren<TextMeshProUGUI>();
            if (allText != null) allText.text = "Todos";
            var allButton = allTab.GetComponent<Button>();
            if (allButton != null)
                allButton.onClick.AddListener(() => FilterByHall(null));

            // Per-hall tabs
            foreach (var hall in manifest.halls)
            {
                var tab = Instantiate(hallTabPrefab, hallTabsContainer);
                var tabText = tab.GetComponentInChildren<TextMeshProUGUI>();
                if (tabText != null) tabText.text = hall.displayName;

                // Set tab accent color
                var tabImage = tab.GetComponent<Image>();
                if (tabImage != null && ColorUtility.TryParseHtmlString(hall.accentColor, out Color color))
                {
                    tabImage.color = color;
                }

                var capturedHallId = hall.hallId;
                var tabButton = tab.GetComponent<Button>();
                if (tabButton != null)
                    tabButton.onClick.AddListener(() => FilterByHall(capturedHallId));
            }
        }

        /// <summary>
        /// Select an event and show its details in the side panel.
        /// </summary>
        private void SelectEvent(EventData evt)
        {
            _selectedEvent = evt;

            if (selectedTitleText != null) selectedTitleText.text = evt.title;
            if (selectedDateText != null) selectedDateText.text = evt.dateDisplay;
            if (selectedSummaryText != null) selectedSummaryText.text = evt.description;

            // Show which hall it belongs to
            if (selectedHallText != null && GalleryManager.Instance?.Manifest != null)
            {
                var hall = GalleryManager.Instance.Manifest.halls.Find(h => h.hallId == evt.hallId);
                selectedHallText.text = hall != null ? $"📍 {hall.displayName}" : "";
            }

            // Update navigate button
            bool isCurrentHall = GalleryManager.Instance?.CurrentHall?.hallId == evt.hallId;
            if (navigateButtonText != null)
                navigateButtonText.text = isCurrentHall ? "Ya estás aquí" : "Ir a esta sala";
            if (navigateButton != null)
                navigateButton.interactable = !isCurrentHall;

            // Highlight selected node
            RefreshNodeStates();
        }

        /// <summary>
        /// Navigate to the hall containing the selected event.
        /// </summary>
        private void OnNavigateClicked()
        {
            if (_selectedEvent == null) return;

            string hallId = _selectedEvent.hallId;
            if (GalleryManager.Instance?.CurrentHall?.hallId != hallId)
            {
                StartCoroutine(GalleryManager.Instance.TransitionToHall(hallId));
            }

            // Close panel after navigation
            _isOpen = false;
            if (panelRoot != null)
                panelRoot.SetActive(false);
        }

        /// <summary>
        /// Filter visible timeline nodes by hall.
        /// </summary>
        private void FilterByHall(string hallId)
        {
            foreach (var node in _nodes)
            {
                if (node.gameObject == null) continue;

                bool visible = string.IsNullOrEmpty(hallId) || node.eventData.hallId == hallId;
                node.gameObject.SetActive(visible);
            }
        }

        /// <summary>
        /// Update node visual states (visited, selected, current hall).
        /// </summary>
        private void RefreshNodeStates()
        {
            string currentHallId = GalleryManager.Instance?.CurrentHall?.hallId;

            foreach (var node in _nodes)
            {
                if (node.image == null) continue;

                if (node.eventData == _selectedEvent)
                    node.image.color = selectedColor;
                else if (node.eventData.hallId == currentHallId)
                    node.image.color = currentHallColor;
                else if (node.eventData.hasBeenVisited)
                    node.image.color = visitedColor;
                else
                    node.image.color = unvisitedColor;
            }
        }

        private void OnEventViewed(EventData evt)
        {
            UpdateProgress();
            if (_isOpen)
                RefreshNodeStates();
        }

        private void OnHallChanged(HallData hall)
        {
            if (_isOpen)
                RefreshNodeStates();
        }

        private void UpdateProgress()
        {
            if (GalleryManager.Instance?.Manifest == null) return;

            int total = GalleryManager.Instance.Manifest.events.Count;
            int visited = GalleryManager.Instance.TotalEventsVisited;

            if (progressText != null)
                progressText.text = $"{visited}/{total} eventos explorados";

            if (progressBar != null)
            {
                progressBar.maxValue = total;
                progressBar.value = visited;
            }
        }

        /// <summary>
        /// Helper struct for tracking timeline nodes.
        /// </summary>
        private struct TimelineNode
        {
            public EventData eventData;
            public GameObject gameObject;
            public Image image;
            public Button button;
        }
    }
}
