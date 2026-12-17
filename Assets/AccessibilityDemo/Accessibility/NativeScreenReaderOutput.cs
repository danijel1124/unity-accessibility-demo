using UnityEngine.Accessibility;

namespace AccessibilityDemo
{
    /// <summary>Unity's native accessibility hierarchy (UI Automation on Windows): the screen reader reads the nodes itself.</summary>
    public sealed class NativeScreenReaderOutput : IScreenReaderOutput
    {
        public void Activate(AccessibilityHierarchy hierarchy) => AssistiveSupport.activeHierarchy = hierarchy;

        public void Withdraw(AccessibilityHierarchy hierarchy)
        {
            if (AssistiveSupport.activeHierarchy == hierarchy)
                AssistiveSupport.activeHierarchy = null;
        }

        public void ScreenEntered(AccessibilityNode focus, string focusText, string announcement)
        {
            if (focus != null)
                AssistiveSupport.notificationDispatcher?.SendScreenChanged(focus);
            if (!string.IsNullOrEmpty(announcement))
                Announce(announcement);
        }

        public void FocusMoved(AccessibilityNode node, string text)
        {
            if (!node.isFocused)
                AssistiveSupport.notificationDispatcher?.SendLayoutChanged(node);
        }

        public void Announce(string text) => AssistiveSupport.notificationDispatcher?.SendAnnouncement(text);

        public void Release() => AssistiveSupport.activeHierarchy = null;
    }
}
