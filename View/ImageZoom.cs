using System;
using System.Linq;

namespace ClipboardWizard.View
{
    /// <summary>
    /// Zoom arithmetic for <see cref="ImageViewerView"/>, kept out of the window so it can be
    /// unit-tested. A zoom of 1 means actual size: one image pixel per screen pixel.
    /// </summary>
    internal static class ImageZoom
    {
        public const double Min = 0.05;
        public const double Max = 16;

        /// <summary>Stops the zoom in/out buttons and keys move between.</summary>
        private static readonly double[] Steps =
            { 0.05, 0.1, 0.25, 1 / 3.0, 0.5, 2 / 3.0, 0.75, 1, 1.5, 2, 3, 4, 6, 8, 12, 16 };

        /// <summary>
        /// The largest zoom at which the whole image fits the viewport. Never above 1: fitting
        /// only ever shrinks a large image, it doesn't blow a small one up into a blur.
        /// </summary>
        public static double Fit(double imageWidth, double imageHeight, double viewportWidth, double viewportHeight)
        {
            if (imageWidth <= 0 || imageHeight <= 0 || viewportWidth <= 0 || viewportHeight <= 0)
            {
                return 1;
            }

            double fit = Math.Min(viewportWidth / imageWidth, viewportHeight / imageHeight);
            return Math.Clamp(fit, Min, 1);
        }

        /// <summary>The next step above <paramref name="current"/>, or <see cref="Max"/>.</summary>
        public static double ZoomIn(double current)
        {
            return Steps.FirstOrDefault(step => step > current * 1.001, Max);
        }

        /// <summary>The next step below <paramref name="current"/>, or <see cref="Min"/>.</summary>
        public static double ZoomOut(double current)
        {
            return Steps.LastOrDefault(step => step < current / 1.001, Min);
        }

        /// <summary>Ctrl+mouse wheel zooms smoothly by a factor per notch rather than in steps.</summary>
        public static double Wheel(double current, int delta)
        {
            double factor = delta > 0 ? 1.25 : 0.8;
            return Math.Clamp(current * factor, Min, Max);
        }
    }
}
