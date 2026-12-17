using System;
using UnityEngine.Accessibility;

namespace AccessibilityDemo
{
    /// <summary>
    /// Where the accessible screens send what the player should hear: the native accessibility
    /// hierarchy for a screen reader, or a voice of the game's own (self-voicing).
    /// </summary>
    public interface IScreenReaderOutput
    {
        /// <summary>The active screen's hierarchy was (re)built.</summary>
        void Activate(AccessibilityHierarchy hierarchy);

        /// <summary>The screen owning <paramref name="hierarchy"/> goes away.</summary>
        void Withdraw(AccessibilityHierarchy hierarchy);

        /// <summary>A screen or overlay was entered: <paramref name="announcement"/> (may be empty) and the focused control.</summary>
        void ScreenEntered(AccessibilityNode focus, string focusText, string announcement);

        /// <summary>The keyboard focus moved to <paramref name="node"/>, described by <paramref name="text"/>.</summary>
        void FocusMoved(AccessibilityNode node, string text);

        /// <summary>A message that is not a focus change (a result, a value change).</summary>
        void Announce(string text);

        /// <summary>This output stops being used.</summary>
        void Release();
    }

    /// <summary>The output in use; switching it re-exposes the active screen through the new output.</summary>
    public static class ScreenReaderOutput
    {
        public static IScreenReaderOutput Current { get; private set; } = new NativeScreenReaderOutput();

        /// <summary>Raised after <see cref="Current"/> changed.</summary>
        public static event Action Changed;

        public static void Use(IScreenReaderOutput output)
        {
            if (output == null || output == Current)
                return;
            Current.Release();
            Current = output;
            Changed?.Invoke();
        }
    }
}
