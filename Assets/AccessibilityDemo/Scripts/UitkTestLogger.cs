using System;
using System.IO;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace AccessibilityDemo
{
    /// <summary>Logs clicks, keyboard focus and screen reader focus of the UI Toolkit test screen to a11y_uitk.log.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class UitkTestLogger : MonoBehaviour
    {
        string _logPath;

        void OnEnable()
        {
            _logPath = Path.Combine(Application.persistentDataPath, "a11y_uitk.log");
            Log($"start; screen reader enabled: {AssistiveSupport.isScreenReaderEnabled}");
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Query<Button>().ForEach(button =>
            {
                button.clicked += () => Log($"clicked: {button.text}");
                button.RegisterCallback<FocusInEvent>(_ => Log($"keyboard focus: {button.text}"));
            });
            root.Query<SliderInt>().ForEach(s => s.RegisterValueChangedCallback(e => Log($"{s.label} = {e.newValue}")));
            root.Query<Toggle>().ForEach(t => t.RegisterValueChangedCallback(e => Log($"{t.label} = {e.newValue}")));
            root.Query<TextField>().ForEach(f => f.RegisterValueChangedCallback(e => Log($"{f.label} = '{e.newValue}'")));
            foreach (var field in new VisualElement[] { root.Q<SliderInt>(), root.Q<Toggle>(), root.Q<TextField>() })
            {
                if (field != null)
                    field.RegisterCallback<FocusInEvent>(_ => Log($"keyboard focus: {field.name}"), TrickleDown.TrickleDown);
            }
            AssistiveSupport.nodeFocusChanged += OnNodeFocusChanged;
        }

        void OnDisable() => AssistiveSupport.nodeFocusChanged -= OnNodeFocusChanged;

        void OnNodeFocusChanged(AccessibilityNode node) => Log($"screen reader focus: {node?.label}");

        void Log(string line) => File.AppendAllText(_logPath, $"{DateTime.Now:HH:mm:ss} {line}\n");
    }
}
