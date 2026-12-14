using ClipboardWizard.View.Control;
using System.Windows;

namespace ClipboardWizard.Tests.View
{
    public class SnippetControlTests
    {
        private static double DragX => SystemParameters.MinimumHorizontalDragDistance;
        private static double DragY => SystemParameters.MinimumVerticalDragDistance;

        [Fact]
        public void IsDrag_FalseForAWobbleOfWindowsOwnDragDistance()
        {
            // Windows' own drag distance used to start a drag, which swallowed the click.
            Assert.False(SnippetControl.IsDrag(new Vector(DragX, DragY)));
            Assert.False(SnippetControl.IsDrag(new Vector(-DragX * 2, DragY * 2)));
        }

        [Fact]
        public void IsDrag_TrueOnceEitherAxisReachesTheThreshold()
        {
            double multiplier = SnippetControl.DragDistanceMultiplier;

            Assert.True(SnippetControl.IsDrag(new Vector(DragX * multiplier, 0)));
            Assert.True(SnippetControl.IsDrag(new Vector(0, -DragY * multiplier)));
        }
    }
}
