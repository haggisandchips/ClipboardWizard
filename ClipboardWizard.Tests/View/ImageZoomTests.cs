using ClipboardWizard.View;

namespace ClipboardWizard.Tests.View
{
    public class ImageZoomTests
    {
        [Fact]
        public void Fit_ShrinksALargeImageByItsTighterDimension()
        {
            // 2000x1000 into 1000x1000: width is the tighter fit, so half size.
            Assert.Equal(0.5, ImageZoom.Fit(2000, 1000, 1000, 1000), 6);
        }

        [Fact]
        public void Fit_NeverEnlargesASmallImage()
        {
            Assert.Equal(1, ImageZoom.Fit(100, 50, 1000, 1000));
        }

        [Fact]
        public void Fit_NeverGoesBelowMin()
        {
            Assert.Equal(ImageZoom.Min, ImageZoom.Fit(100_000, 100_000, 100, 100));
        }

        [Theory]
        [InlineData(0, 100, 100, 100)]
        [InlineData(100, 100, 0, 100)]
        public void Fit_WithAnEmptySizeFallsBackToActualSize(double imageWidth, double imageHeight, double viewportWidth, double viewportHeight)
        {
            // Before the window has been laid out the viewport is 0x0.
            Assert.Equal(1, ImageZoom.Fit(imageWidth, imageHeight, viewportWidth, viewportHeight));
        }

        [Theory]
        [InlineData(1, 1.5)]
        [InlineData(0.75, 1)]
        [InlineData(0.8, 1)]
        [InlineData(0.3, 1 / 3.0)]
        public void ZoomIn_GoesToTheNextStepUp(double current, double expected)
        {
            Assert.Equal(expected, ImageZoom.ZoomIn(current), 6);
        }

        [Theory]
        [InlineData(1, 0.75)]
        [InlineData(1.5, 1)]
        [InlineData(0.8, 0.75)]
        public void ZoomOut_GoesToTheNextStepDown(double current, double expected)
        {
            Assert.Equal(expected, ImageZoom.ZoomOut(current), 6);
        }

        [Fact]
        public void ZoomInAndOut_StopAtTheLimits()
        {
            Assert.Equal(ImageZoom.Max, ImageZoom.ZoomIn(ImageZoom.Max));
            Assert.Equal(ImageZoom.Min, ImageZoom.ZoomOut(ImageZoom.Min));
        }

        [Fact]
        public void Wheel_ZoomsByAFactorPerNotchWithinTheLimits()
        {
            Assert.Equal(1.25, ImageZoom.Wheel(1, 120), 6);
            Assert.Equal(0.8, ImageZoom.Wheel(1, -120), 6);
            Assert.Equal(ImageZoom.Max, ImageZoom.Wheel(ImageZoom.Max, 120));
            Assert.Equal(ImageZoom.Min, ImageZoom.Wheel(ImageZoom.Min, -120));
        }
    }
}
