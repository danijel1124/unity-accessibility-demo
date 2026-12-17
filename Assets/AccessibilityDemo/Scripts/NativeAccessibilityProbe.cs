using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Accessibility;

namespace AccessibilityDemo
{
    /// <summary>
    /// Double-speech test: exposes the UAP test menu additionally through Unity's native screen reader
    /// hierarchy and logs what the operating system reports to a11y_probe.log in persistentDataPath.
    /// </summary>
    public class NativeAccessibilityProbe : MonoBehaviour
    {
        static readonly (string objectName, string label, AccessibilityRole role)[] Elements =
        {
            // "Nativ:" makes the native path audibly distinct from UAP's identical texts.
            ("Title", "Nativ: Stranded Beyond UAP-Test", AccessibilityRole.Header),
            ("Neues Spiel", "Nativ: Neues Spiel", AccessibilityRole.Button),
            ("Einstellungen", "Nativ: Einstellungen", AccessibilityRole.Button),
            ("Beenden", "Nativ: Beenden", AccessibilityRole.Button),
        };

        AccessibilityHierarchy _hierarchy;
        readonly List<(AccessibilityNode node, RectTransform rect)> _nodes = new List<(AccessibilityNode, RectTransform)>();
        string _logPath;

        void OnEnable()
        {
            _logPath = Path.Combine(Application.persistentDataPath, "a11y_probe.log");
            Log($"start; screen reader enabled: {AssistiveSupport.isScreenReaderEnabled}");

            _hierarchy = new AccessibilityHierarchy();
            foreach (var (objectName, label, role) in Elements)
            {
                var go = GameObject.Find(objectName);
                if (go == null)
                {
                    Log($"missing object {objectName}");
                    continue;
                }
                var node = _hierarchy.AddNode(label);
                node.role = role;
                node.invoked += () =>
                {
                    Log($"invoked: {label}");
                    return true;
                };
                _nodes.Add((node, go.GetComponent<RectTransform>()));
            }
            UpdateFrames();

            AssistiveSupport.activeHierarchy = _hierarchy;
            AssistiveSupport.screenReaderStatusChanged += OnScreenReaderStatusChanged;
            AssistiveSupport.nodeFocusChanged += OnNodeFocusChanged;
        }

        void OnDisable()
        {
            AssistiveSupport.screenReaderStatusChanged -= OnScreenReaderStatusChanged;
            AssistiveSupport.nodeFocusChanged -= OnNodeFocusChanged;
            AssistiveSupport.activeHierarchy = null;
        }

        void Update() => UpdateFrames();

        /// <summary>Screen rectangles with a top-left origin, taken from the overlay canvas corners.</summary>
        void UpdateFrames()
        {
            var corners = new Vector3[4];
            foreach (var (node, rect) in _nodes)
            {
                rect.GetWorldCorners(corners);
                float top = Screen.height - corners[1].y;
                node.frame = new Rect(corners[0].x, top, corners[2].x - corners[0].x, corners[1].y - corners[0].y);
            }
        }

        void OnScreenReaderStatusChanged(bool enabled)
        {
            Log($"screen reader status changed: {enabled}");
            if (enabled)
                AssistiveSupport.activeHierarchy = _hierarchy;
        }

        void OnNodeFocusChanged(AccessibilityNode node) => Log($"native focus: {node?.label}");

        void Log(string line) => File.AppendAllText(_logPath, $"{DateTime.Now:HH:mm:ss} {line}\n");
    }
}
