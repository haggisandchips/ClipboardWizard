using System;
using System.Windows;

namespace ClipboardWizard.View
{
    /// <summary>
    /// When a press becomes a drag, for every drag source in the app (snippet tiles and
    /// category headers). A started drag swallows the click it began as - the drag loop takes
    /// the mouse away from the button, so it never sees the release - and clicking is what
    /// these elements are mostly for, so this asks for well over Windows' own drag distance
    /// (4 px by default): at 4 px a slight wobble or a touchpad tap lost clicks.
    /// </summary>
    internal static class DragGesture
    {
        /// <summary>The required movement, as a multiple of Windows' own drag distance.</summary>
        internal const double DistanceMultiplier = 3;

        internal static bool IsDrag(Vector moved)
        {
            return Math.Abs(moved.X) >= SystemParameters.MinimumHorizontalDragDistance * DistanceMultiplier
                || Math.Abs(moved.Y) >= SystemParameters.MinimumVerticalDragDistance * DistanceMultiplier;
        }
    }
}
