using ClipboardWizard.View;
using System.Windows;

namespace ClipboardWizard.Tests.View
{
    public class DragGestureTests
    {
        private static double DragX => SystemParameters.MinimumHorizontalDragDistance;
        private static double DragY => SystemParameters.MinimumVerticalDragDistance;

        [Fact]
        public void IsDrag_FalseForAWobbleOfWindowsOwnDragDistance()
        {
            // Windows' own drag distance used to start a drag, which swallowed the click.
            Assert.False(DragGesture.IsDrag(new Vector(DragX, DragY)));
            Assert.False(DragGesture.IsDrag(new Vector(-DragX * 2, DragY * 2)));
        }

        [Fact]
        public void IsDrag_TrueOnceEitherAxisReachesTheThreshold()
        {
            double multiplier = DragGesture.DistanceMultiplier;

            Assert.True(DragGesture.IsDrag(new Vector(DragX * multiplier, 0)));
            Assert.True(DragGesture.IsDrag(new Vector(0, -DragY * multiplier)));
        }
    }
}
