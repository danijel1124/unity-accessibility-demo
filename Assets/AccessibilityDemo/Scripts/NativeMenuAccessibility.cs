using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AccessibilityDemo
{
    /// <summary>
    /// Exposes a vertical uGUI menu through Unity's native screen reader hierarchy (UI Automation on
    /// Windows) and couples it to the keyboard: arrows move the uGUI selection (explicit, wrapping
    /// navigation), Tab/Shift+Tab step through the buttons, Enter submits. Every selection change
    /// moves the screen reader focus to the matching node; screen reader focus changes move the
    /// selection back. Logs to a11y_native.log in persistentDataPath.
    /// </summary>
    public class NativeMenuAccessibility : MonoBehaviour
    {
        [SerializeField] RectTransform title;
        [SerializeField] string titleLabel;
        [SerializeField] List<Button> buttons = new List<Button>();

        AccessibilityHierarchy _hierarchy;
        readonly Dictionary<GameObject, AccessibilityNode> _nodeByButton = new Dictionary<GameObject, AccessibilityNode>();
        readonly Dictionary<AccessibilityNode, Button> _buttonByNode = new Dictionary<AccessibilityNode, Button>();
        readonly List<(AccessibilityNode node, RectTransform rect)> _frames = new List<(AccessibilityNode, RectTransform)>();
        string _logPath;

        void OnEnable()
        {
            _logPath = Path.Combine(Application.persistentDataPath, "a11y_native.log");
            Log($"start; screen reader enabled: {AssistiveSupport.isScreenReaderEnabled}");

            BuildHierarchy();
            ConfigureNavigation();

            AssistiveSupport.activeHierarchy = _hierarchy;
            AssistiveSupport.screenReaderStatusChanged += OnScreenReaderStatusChanged;
            AssistiveSupport.nodeFocusChanged += OnNodeFocusChanged;

            if (buttons.Count > 0)
                EventSystem.current.SetSelectedGameObject(buttons[0].gameObject);
        }

        void OnDisable()
        {
            AssistiveSupport.screenReaderStatusChanged -= OnScreenReaderStatusChanged;
            AssistiveSupport.nodeFocusChanged -= OnNodeFocusChanged;
            AssistiveSupport.activeHierarchy = null;
        }

        /// <summary>Title first, then the buttons in list order; this order is the navigation order.</summary>
        void BuildHierarchy()
        {
            _hierarchy = new AccessibilityHierarchy();
            if (title != null)
            {
                var titleNode = _hierarchy.AddNode(titleLabel);
                titleNode.role = AccessibilityRole.Header;
                _frames.Add((titleNode, title));
            }
            foreach (var button in buttons)
            {
                var text = button.GetComponentInChildren<Text>();
                var label = text != null ? text.text : button.name;
                var node = _hierarchy.AddNode(label);
                node.role = AccessibilityRole.Button;
                var target = button;
                node.invoked += () =>
                {
                    Log($"invoked by screen reader: {label}");
                    target.onClick.Invoke();
                    return true;
                };
                _nodeByButton[button.gameObject] = node;
                _buttonByNode[node] = button;
                _frames.Add((node, (RectTransform)button.transform));
                if (!button.TryGetComponent<SelectionRelay>(out var relay))
                    relay = button.gameObject.AddComponent<SelectionRelay>();
                relay.Selected += OnButtonSelected;
                button.onClick.AddListener(() => Log($"clicked: {label}"));
            }
            UpdateFrames();
        }

        /// <summary>Explicit up/down links with wrap-around, so arrow navigation never leaves the menu.</summary>
        void ConfigureNavigation()
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                var nav = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = buttons[(i - 1 + buttons.Count) % buttons.Count],
                    selectOnDown = buttons[(i + 1) % buttons.Count],
                };
                buttons[i].navigation = nav;
            }
        }

        void Update()
        {
            UpdateFrames();
            var keyboard = Keyboard.current;
            if (keyboard == null || buttons.Count == 0 || !keyboard.tabKey.wasPressedThisFrame)
                return;
            int current = buttons.FindIndex(b => b.gameObject == EventSystem.current.currentSelectedGameObject);
            int step = keyboard.shiftKey.isPressed ? -1 : 1;
            int next = current < 0 ? 0 : (current + step + buttons.Count) % buttons.Count;
            EventSystem.current.SetSelectedGameObject(buttons[next].gameObject);
        }

        void OnButtonSelected(GameObject button)
        {
            if (!_nodeByButton.TryGetValue(button, out var node) || node.isFocused)
                return;
            Log($"keyboard selected: {node.label}; moving screen reader focus");
            AssistiveSupport.notificationDispatcher.SendLayoutChanged(node);
        }

        void OnNodeFocusChanged(AccessibilityNode node)
        {
            Log($"screen reader focus: {node?.label}");
            if (node != null && _buttonByNode.TryGetValue(node, out var button)
                && EventSystem.current.currentSelectedGameObject != button.gameObject)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
        }

        void OnScreenReaderStatusChanged(bool enabled)
        {
            Log($"screen reader status changed: {enabled}");
            if (enabled)
                AssistiveSupport.activeHierarchy = _hierarchy;
        }

        /// <summary>Screen rectangles with a top-left origin, taken from the overlay canvas corners.</summary>
        void UpdateFrames()
        {
            var corners = new Vector3[4];
            foreach (var (node, rect) in _frames)
            {
                rect.GetWorldCorners(corners);
                node.frame = new Rect(corners[0].x, Screen.height - corners[1].y, corners[2].x - corners[0].x, corners[1].y - corners[0].y);
            }
        }

        void Log(string line) => File.AppendAllText(_logPath, $"{DateTime.Now:HH:mm:ss} {line}\n");
    }
}
