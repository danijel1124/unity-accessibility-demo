using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace AccessibilityDemo
{
    /// <summary>
    /// Makes a UI Toolkit screen usable with a screen reader through Unity's native hierarchy
    /// (UI Automation on Windows).
    /// <list type="bullet">
    /// <item>Only the active scope (see <see cref="Enter"/>) is exposed; elements hidden with display:none are left out.</item>
    /// <item>Controls (Button, Toggle, SliderInt, TextField) become interactive nodes; Labels with the USS
    /// class "a11y-header" or "a11y-text" become static nodes. Document order is reading and Tab order.</item>
    /// <item>Up/Down and Tab/Shift+Tab cycle the keyboard focus through the controls; Left/Right stay
    /// with the focused control (slider value, text cursor).</item>
    /// <item>Every keyboard focus change moves the screen reader focus to the matching node; actions
    /// performed from the screen reader (activate, increment, decrement) reach the control.</item>
    /// </list>
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class AccessibleScreen : MonoBehaviour
    {
        public const string HeaderClass = "a11y-header";
        public const string TextClass = "a11y-text";

        AccessibilityHierarchy _hierarchy = new AccessibilityHierarchy();
        readonly List<VisualElement> _controls = new List<VisualElement>();
        readonly Dictionary<VisualElement, AccessibilityNode> _nodes = new Dictionary<VisualElement, AccessibilityNode>();
        const string ToggleOn = "aktiviert";
        const string ToggleOff = "nicht aktiviert";

        VisualElement _root;
        VisualElement _scope;
        bool _entryPending;
        string _entryAnnouncement;
        /// <summary>Control focused by <see cref="CompleteEntry"/>; its FocusIn is covered by the screen-changed notification.</summary>
        VisualElement _entryFocusTarget;
        int _entryFrame;
        VisualElement _focusedControl;
        VisualElement _initialFocus;
        /// <summary>The screen whose hierarchy was built last, i.e. the one the player is in.</summary>
        static AccessibleScreen _active;
        ScopeNavigation _navigation = ScopeNavigation.Default;
        /// <summary>Controls whose value-change announcements are registered (once per control, across rebuilds).</summary>
        readonly HashSet<VisualElement> _wired = new HashSet<VisualElement>();

        public const string FocusedClass = "a11y-focused";

        /// <summary>Focusable controls of the active scope in navigation order.</summary>
        public IReadOnlyList<VisualElement> Controls => _controls;

        /// <summary>Exposed elements of the active scope with their nodes, in reading order.</summary>
        public IReadOnlyDictionary<VisualElement, AccessibilityNode> Nodes => _nodes;

        void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            _root.RegisterCallback<NavigationMoveEvent>(OnNavigationMove, TrickleDown.TrickleDown);
            _root.RegisterCallback<FocusInEvent>(OnFocusIn, TrickleDown.TrickleDown);
            AssistiveSupport.screenReaderStatusChanged += OnScreenReaderStatusChanged;
            ScreenReaderOutput.Changed += OnOutputChanged;
            if (_scope == null)
                Enter(_root, null);
        }

        void OnDisable()
        {
            _root?.UnregisterCallback<NavigationMoveEvent>(OnNavigationMove, TrickleDown.TrickleDown);
            _root?.UnregisterCallback<FocusInEvent>(OnFocusIn, TrickleDown.TrickleDown);
            AssistiveSupport.screenReaderStatusChanged -= OnScreenReaderStatusChanged;
            ScreenReaderOutput.Changed -= OnOutputChanged;
            ScreenReaderOutput.Current.Withdraw(_hierarchy);
            if (_active == this)
                _active = null;
        }

        /// <summary>Withdraws the hierarchy before the window is torn down, so the screen reader stops querying it.</summary>
        void OnApplicationQuit() => ScreenReaderOutput.Current.Withdraw(_hierarchy);

        /// <summary>
        /// Makes <paramref name="scope"/> the active area (e.g. a screen or an overlay). Once it is laid
        /// out, its nodes are built, its first control gets the focus and the screen reader is told that
        /// the screen changed. Then <paramref name="announcement"/> (state read on entering, may be null)
        /// is spoken together with the texts marked "a11y-text" in the scope.
        /// <paramref name="initialFocus"/> replaces the first control as the entry focus;
        /// <paramref name="navigation"/> sets the arrow axis and wrap behaviour (default: Up/Down, wrapping).
        /// </summary>
        public void Enter(VisualElement scope, string announcement, VisualElement initialFocus = null,
            ScopeNavigation navigation = null)
        {
            _scope = scope;
            _entryAnnouncement = announcement;
            _initialFocus = initialFocus;
            _navigation = navigation ?? ScopeNavigation.Default;
            _entryPending = true;
        }

        void Rebuild()
        {
            _hierarchy = new AccessibilityHierarchy();
            _controls.Clear();
            _nodes.Clear();
            _scope.Query<VisualElement>().Where(IsShown).ForEach(AddNodeFor);
            for (int i = 0; i < _controls.Count; i++)
                _controls[i].tabIndex = i;
            if (_nodes.Count == 0)
                Debug.LogError($"AccessibleScreen on '{name}': no accessible elements in scope '{_scope.name}'.");
            _active = this;
            ScreenReaderOutput.Current.Activate(_hierarchy);
        }

        bool IsShown(VisualElement element)
        {
            for (var e = element; e != null && e != _scope.parent; e = e.parent)
            {
                if (e.style.display == DisplayStyle.None || e.resolvedStyle.display == DisplayStyle.None)
                    return false;
            }
            return true;
        }

        void AddNodeFor(VisualElement element)
        {
            switch (element)
            {
                case Button button:
                    AddControl(button, AccessibilityRole.Button).invoked += () => Submit(button);
                    break;
                case Toggle toggle:
                    AddControl(toggle, AccessibilityRole.Toggle).invoked += () =>
                    {
                        toggle.value = !toggle.value;
                        return true;
                    };
                    break;
                case SliderInt slider:
                    var sliderNode = AddControl(slider, AccessibilityRole.Slider);
                    sliderNode.incremented += () => slider.value = Mathf.Min(slider.highValue, slider.value + Step(slider));
                    sliderNode.decremented += () => slider.value = Mathf.Max(slider.lowValue, slider.value - Step(slider));
                    break;
                case TextField field:
                    AddControl(field, AccessibilityRole.TextField);
                    break;
                case Label label when label.ClassListContains(HeaderClass) || label.ClassListContains(TextClass):
                    var node = _hierarchy.AddNode(label.text);
                    node.role = label.ClassListContains(HeaderClass) ? AccessibilityRole.Header : AccessibilityRole.StaticText;
                    _nodes[label] = node;
                    break;
            }
        }

        AccessibilityNode AddControl(VisualElement control, AccessibilityRole role)
        {
            var node = _hierarchy.AddNode(LabelOf(control));
            node.role = role;
            control.focusable = true;
            _controls.Add(control);
            _nodes[control] = node;
            WireValueAnnouncements(control);
            return node;
        }

        /// <summary>
        /// Speaks user-made changes of the focused control: the new slider value, the new toggle state,
        /// or the characters deleted from a text field (typed characters are echoed by the screen reader itself).
        /// </summary>
        void WireValueAnnouncements(VisualElement control)
        {
            if (!_wired.Add(control))
                return;
            switch (control)
            {
                case SliderInt slider:
                    slider.RegisterValueChangedCallback(e => AnnounceIfFocused(slider, e.newValue.ToString()));
                    break;
                case Toggle toggle:
                    toggle.RegisterValueChangedCallback(e => AnnounceIfFocused(toggle, e.newValue ? ToggleOn : ToggleOff));
                    break;
                case TextField field:
                    field.RegisterValueChangedCallback(e => AnnounceIfFocused(field, TextEdit.DeletedText(e.previousValue, e.newValue)));
                    break;
            }
        }

        void AnnounceIfFocused(VisualElement control, string text)
        {
            if (!string.IsNullOrEmpty(text) && ControlOf(_root.focusController?.focusedElement) == control)
                Announce(text);
        }

        static int Step(SliderInt slider) => Mathf.Max(1, (slider.highValue - slider.lowValue) / 10);

        static bool Submit(Button button)
        {
            using (var evt = NavigationSubmitEvent.GetPooled())
            {
                evt.target = button;
                button.SendEvent(evt);
            }
            return true;
        }

        /// <summary>Gives <paramref name="element"/> a screen reader label that replaces its visible text (null removes it).</summary>
        public static void SetSpokenLabel(VisualElement element, string label) =>
            element.userData = label != null ? new SpokenLabel(label) : null;

        sealed class SpokenLabel
        {
            public readonly string Text;
            public SpokenLabel(string text) => Text = text;
        }

        static string LabelOf(VisualElement element)
        {
            if (element.userData is SpokenLabel spoken)
                return spoken.Text;
            switch (element)
            {
                case Button button: return button.text;
                case Toggle toggle: return toggle.label;
                case SliderInt slider: return slider.label;
                case TextField field: return field.label;
                case Label label: return label.text;
                default: return element.name;
            }
        }

        static string ValueOf(VisualElement element)
        {
            switch (element)
            {
                case SliderInt slider: return slider.value.ToString();
                case TextField field: return field.value;
                default: return null;
            }
        }

        void Update()
        {
            if (_scope == null)
                return;
            if (_entryPending && _scope.panel != null && _scope.worldBound.width > 0)
                CompleteEntry();
            RefreshNodes();
            // The entry focus is expected within one frame; an older target must not swallow a later real move.
            if (_entryFocusTarget != null && Time.frameCount > _entryFrame + 1)
                _entryFocusTarget = null;
        }

        /// <summary>Runs after the scope's layout pass, so display:none changes from the same frame are resolved.</summary>
        void CompleteEntry()
        {
            _entryPending = false;
            Rebuild();
            // Labels, hints and frames must be current before the screen reader is pointed at the first control.
            RefreshNodes();
            AccessibilityNode focusNode = null;
            string focusText = null;
            if (_controls.Count > 0)
            {
                var first = _initialFocus != null && _controls.Contains(_initialFocus) ? _initialFocus : _controls[0];
                if (ControlOf(_root.focusController?.focusedElement) != first)
                {
                    _entryFocusTarget = first;
                    _entryFrame = Time.frameCount;
                }
                first.Focus();
                MarkFocused(first);
                focusNode = _nodes[first];
                focusText = SpokenText(first);
            }
            ScreenReaderOutput.Current.ScreenEntered(focusNode, focusText, EntryAnnouncement());
        }

        /// <summary>
        /// What a voice of the game's own says for a control: its label, value or toggle state, then its hint
        /// (a screen reader reads the node's own fields instead).
        /// </summary>
        string SpokenText(VisualElement element)
        {
            var parts = new List<string> { LabelOf(element) };
            var value = ValueOf(element);
            if (!string.IsNullOrEmpty(value))
                parts.Add(value);
            if (element is Toggle toggle)
                parts.Add(toggle.value ? ToggleOn : ToggleOff);
            var text = string.Join(", ", parts);
            return string.IsNullOrEmpty(element.tooltip) ? text : text + ". " + element.tooltip;
        }

        /// <summary>The caller's announcement followed by the texts marked "a11y-text" in the scope.</summary>
        string EntryAnnouncement()
        {
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(_entryAnnouncement))
                parts.Add(_entryAnnouncement);
            foreach (var element in _nodes.Keys)
            {
                if (element is Label label && label.ClassListContains(TextClass) && !string.IsNullOrEmpty(label.text))
                    parts.Add(label.text);
            }
            return string.Join(" ", parts);
        }

        /// <summary>Marks the focused control with the USS class "a11y-focused" (UI Toolkit has no :focus-within).</summary>
        void MarkFocused(VisualElement control)
        {
            _focusedControl?.RemoveFromClassList(FocusedClass);
            _focusedControl = control;
            _focusedControl?.AddToClassList(FocusedClass);
        }

        /// <summary>Keeps labels, values, toggle states and frames in sync; localized texts may arrive late.</summary>
        void RefreshNodes()
        {
            // Assign only on change: each assignment may raise a UI Automation event.
            foreach (var pair in _nodes)
            {
                var element = pair.Key;
                var node = pair.Value;
                var label = LabelOf(element);
                if (node.label != label)
                    node.label = label;
                var value = ValueOf(element);
                if (node.value != value)
                    node.value = value;
                // The element's tooltip doubles as the screen reader's help text (UIA HelpText).
                var hint = string.IsNullOrEmpty(element.tooltip) ? null : element.tooltip;
                if (node.hint != hint)
                    node.hint = hint;
                if (element is Toggle toggle)
                {
                    var state = toggle.value ? AccessibilityState.Selected : AccessibilityState.None;
                    if (node.state != state)
                        node.state = state;
                }
                if (element.panel == null)
                    continue;
                float scale = element.panel.scaledPixelsPerPoint;
                var bounds = element.worldBound;
                var frame = new Rect(bounds.position * scale, bounds.size * scale);
                if (node.frame != frame)
                    node.frame = frame;
            }
        }

        /// <summary>The control owning the event target (focus may land on an inner element, e.g. of a TextField).</summary>
        VisualElement ControlOf(IEventHandler target)
        {
            for (var e = target as VisualElement; e != null; e = e.parent)
            {
                if (_controls.Contains(e))
                    return e;
            }
            return null;
        }

        void OnFocusIn(FocusInEvent evt)
        {
            var control = ControlOf(evt.target);
            if (control != null)
                MarkFocused(control);
            if (control != null && control == _entryFocusTarget)
            {
                _entryFocusTarget = null;
                return;
            }
            _entryFocusTarget = null;
            if (control != null && _nodes.TryGetValue(control, out var node))
                ScreenReaderOutput.Current.FocusMoved(node, SpokenText(control));
        }

        /// <summary>
        /// The scope's arrow axis and Tab/Shift+Tab move through the controls (wrapping or stopping at the
        /// edges); Left/Right adjust sliders; the other arrow axis does nothing.
        /// </summary>
        void OnNavigationMove(NavigationMoveEvent evt)
        {
            if (ControlOf(evt.target) is SliderInt slider
                && (evt.direction == NavigationMoveEvent.Direction.Left || evt.direction == NavigationMoveEvent.Direction.Right))
            {
                // Sliders move in tenths of their range instead of single units.
                int delta = evt.direction == NavigationMoveEvent.Direction.Right ? Step(slider) : -Step(slider);
                slider.value = Mathf.Clamp(slider.value + delta, slider.lowValue, slider.highValue);
                evt.StopPropagation();
                _root.focusController?.IgnoreEvent(evt);
                return;
            }

            int step = _navigation.StepFor(evt.direction);
            evt.StopPropagation();
            _root.focusController?.IgnoreEvent(evt);
            if (step == 0 || _controls.Count == 0)
                return;
            int current = _controls.IndexOf(ControlOf(evt.target));
            int next;
            if (current < 0)
                next = 0;
            else if (_navigation.Wrap)
                next = (current + step + _controls.Count) % _controls.Count;
            else
                next = Mathf.Clamp(current + step, 0, _controls.Count - 1);
            if (next != current)
                _controls[next].Focus();
        }

        void OnScreenReaderStatusChanged(bool enabled)
        {
            if (enabled && _active == this)
                ScreenReaderOutput.Current.Activate(_hierarchy);
        }

        /// <summary>A new output takes over the screen that is active now.</summary>
        void OnOutputChanged()
        {
            if (_active == this)
                ScreenReaderOutput.Current.Activate(_hierarchy);
        }

        /// <summary>Speaks a message through the current output without moving the focus.</summary>
        public static void Announce(string text) => ScreenReaderOutput.Current.Announce(text);
    }
}
