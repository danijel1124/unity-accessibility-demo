using UnityEngine.UIElements;

namespace AccessibilityDemo
{
    /// <summary>How the arrow keys move through the controls of an accessible scope.</summary>
    public sealed class ScopeNavigation
    {
        /// <summary>Up/Down, wrapping at the ends.</summary>
        public static readonly ScopeNavigation Default = new ScopeNavigation(horizontal: false, wrap: true);

        /// <summary>True: Left/Right navigate and Up/Down do nothing; false: the other way round.</summary>
        public bool Horizontal { get; }

        /// <summary>True: moving past the last control returns to the first; false: the move stops at the edge.</summary>
        public bool Wrap { get; }

        /// <summary>True: Tab/Shift+Tab move through the controls; false: they are left to the screen (e.g. to switch lists).</summary>
        public bool TabNavigates { get; }

        public ScopeNavigation(bool horizontal, bool wrap, bool tabNavigates = true)
        {
            Horizontal = horizontal;
            Wrap = wrap;
            TabNavigates = tabNavigates;
        }

        /// <summary>-1 (back), +1 (forward) or 0 (direction not used by this scope).</summary>
        public int StepFor(NavigationMoveEvent.Direction direction)
        {
            switch (direction)
            {
                case NavigationMoveEvent.Direction.Previous: return TabNavigates ? -1 : 0;
                case NavigationMoveEvent.Direction.Next: return TabNavigates ? 1 : 0;
                case NavigationMoveEvent.Direction.Up: return Horizontal ? 0 : -1;
                case NavigationMoveEvent.Direction.Down: return Horizontal ? 0 : 1;
                case NavigationMoveEvent.Direction.Left: return Horizontal ? -1 : 0;
                case NavigationMoveEvent.Direction.Right: return Horizontal ? 1 : 0;
                default: return 0;
            }
        }
    }
}
