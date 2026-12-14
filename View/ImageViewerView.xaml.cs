using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ClipboardWizard.View
{
    /// <summary>
    /// Read-only viewer for an image snippet. Opens fitted to the window; zooms by button,
    /// Ctrl+wheel or keyboard; at any size bigger than the window it scrolls, and can be
    /// dragged to pan. The zoom arithmetic itself lives in <see cref="ImageZoom"/>.
    /// </summary>
    public partial class ImageViewerView
    {
        /// <summary>Room for the title bar, toolbar and borders when sizing the window to the image.</summary>
        private const double ChromeWidth = 40;
        private const double ChromeHeight = 110;

        private readonly BitmapSource _image;

        /// <summary>1 = actual size, one image pixel per screen pixel.</summary>
        private double _zoom = 1;

        /// <summary>While true, resizing the window re-fits the image. Any manual zoom turns it off.</summary>
        private bool _fit = true;

        private Point? _panStart;
        private double _panStartHorizontal;
        private double _panStartVertical;

        public ImageViewerView(BitmapSource image, string title, Window mainWindow)
        {
            InitializeComponent();

            _image = image;
            Title = title;
            ViewerImage.Source = image;
            PixelSizeText.Text = $"{image.PixelWidth} × {image.PixelHeight}";

            // Open just big enough for the image at actual size, but never more than most of
            // the screen - anything bigger opens fitted and can be zoomed from there.
            DpiScale dpi = VisualTreeHelper.GetDpi(mainWindow);
            Rect workArea = SystemParameters.WorkArea;
            Width = Math.Clamp(image.PixelWidth / dpi.DpiScaleX + ChromeWidth, MinWidth, Math.Max(MinWidth, workArea.Width * 0.8));
            Height = Math.Clamp(image.PixelHeight / dpi.DpiScaleY + ChromeHeight, MinHeight, Math.Max(MinHeight, workArea.Height * 0.8));

            CentreOver(mainWindow);

            // Not owned (see the XAML comment), so it wouldn't otherwise close with the main
            // window - and with the default ShutdownMode it would keep the app running.
            mainWindow.Closed += MainWindow_Closed;
            Closed += (_, _) => mainWindow.Closed -= MainWindow_Closed;
        }

        private void MainWindow_Closed(object sender, EventArgs e)
        {
            Close();
        }

        /// <summary>
        /// Stands in for WindowStartupLocation.CenterOwner, which needs an owner: centred over
        /// the main window while it's on screen, else on the primary screen, and kept within the
        /// desktop either way.
        /// </summary>
        private void CentreOver(Window mainWindow)
        {
            Rect area = mainWindow.WindowState == WindowState.Normal
                ? new Rect(mainWindow.Left, mainWindow.Top, mainWindow.ActualWidth, mainWindow.ActualHeight)
                : SystemParameters.WorkArea;

            double left = area.Left + (area.Width - Width) / 2;
            double top = area.Top + (area.Height - Height) / 2;

            Left = Math.Clamp(left, SystemParameters.VirtualScreenLeft,
                Math.Max(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - Width));
            Top = Math.Clamp(top, SystemParameters.VirtualScreenTop,
                Math.Max(SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - Height));
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            FitToWindow();
        }

        private void Window_DpiChanged(object sender, DpiChangedEventArgs e)
        {
            // Dragged onto a monitor with different scaling: the same zoom now needs a
            // different size in device-independent units.
            if (_fit)
            {
                FitToWindow();
            }
            else
            {
                ApplyZoom(_zoom, null);
            }
        }

        private void Scroller_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_fit)
            {
                FitToWindow();
            }
        }

        private void Fit_Click(object sender, RoutedEventArgs e)
        {
            FitToWindow();
        }

        private void ActualSize_Click(object sender, RoutedEventArgs e)
        {
            ZoomManually(1, null);
        }

        private void ZoomIn_Click(object sender, RoutedEventArgs e)
        {
            ZoomManually(ImageZoom.ZoomIn(_zoom), null);
        }

        private void ZoomOut_Click(object sender, RoutedEventArgs e)
        {
            ZoomManually(ImageZoom.ZoomOut(_zoom), null);
        }

        private void Scroller_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            // A plain wheel scrolls as usual; Ctrl+wheel zooms around the mouse pointer.
            if ((Keyboard.Modifiers & ModifierKeys.Control) == 0)
            {
                return;
            }

            e.Handled = true;
            ZoomManually(ImageZoom.Wheel(_zoom, e.Delta), e.GetPosition(Scroller));
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;

            switch (e.Key)
            {
                case Key.Escape:
                    Close();
                    break;
                case Key.OemPlus or Key.Add when ctrl:
                    ZoomManually(ImageZoom.ZoomIn(_zoom), null);
                    break;
                case Key.OemMinus or Key.Subtract when ctrl:
                    ZoomManually(ImageZoom.ZoomOut(_zoom), null);
                    break;
                case Key.D0 or Key.NumPad0 when ctrl:
                    FitToWindow();
                    break;
                case Key.D1 or Key.NumPad1 when ctrl:
                    ZoomManually(1, null);
                    break;
                default:
                    return;
            }

            e.Handled = true;
        }

        private void Image_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (!IsScrollable())
            {
                return;
            }

            _panStart = e.GetPosition(Scroller);
            _panStartHorizontal = Scroller.HorizontalOffset;
            _panStartVertical = Scroller.VerticalOffset;
            ViewerImage.CaptureMouse();
            e.Handled = true;
        }

        private void Image_MouseMove(object sender, MouseEventArgs e)
        {
            if (_panStart is not Point start)
            {
                return;
            }

            Point now = e.GetPosition(Scroller);
            Scroller.ScrollToHorizontalOffset(_panStartHorizontal - (now.X - start.X));
            Scroller.ScrollToVerticalOffset(_panStartVertical - (now.Y - start.Y));
        }

        private void Image_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_panStart == null)
            {
                return;
            }

            _panStart = null;
            ViewerImage.ReleaseMouseCapture();
            e.Handled = true;
        }

        private void FitToWindow()
        {
            _fit = true;
            FitButton.IsChecked = true;

            DpiScale dpi = VisualTreeHelper.GetDpi(this);
            // A couple of units' slack so rounding can't make a scrollbar flicker on and off.
            double zoom = ImageZoom.Fit(
                _image.PixelWidth / dpi.DpiScaleX,
                _image.PixelHeight / dpi.DpiScaleY,
                Scroller.ActualWidth - 2,
                Scroller.ActualHeight - 2);
            ApplyZoom(zoom, null);
        }

        private void ZoomManually(double zoom, Point? anchor)
        {
            _fit = false;
            FitButton.IsChecked = false;
            ApplyZoom(zoom, anchor);
        }

        /// <summary>
        /// Resizes the image to <paramref name="zoom"/>, keeping the point under
        /// <paramref name="anchor"/> (a position in the viewport; its centre when null) where it
        /// is, so zooming doesn't throw you off the part you were looking at.
        /// </summary>
        private void ApplyZoom(double zoom, Point? anchor)
        {
            Point viewportPoint = anchor ?? new Point(Scroller.ViewportWidth / 2, Scroller.ViewportHeight / 2);

            // Where the anchor falls on the image, as a fraction of its width and height.
            double fractionX = 0.5;
            double fractionY = 0.5;
            if (ViewerImage.ActualWidth > 0 && ViewerImage.ActualHeight > 0)
            {
                Point onImage = Scroller.TranslatePoint(viewportPoint, ViewerImage);
                fractionX = Math.Clamp(onImage.X / ViewerImage.ActualWidth, 0, 1);
                fractionY = Math.Clamp(onImage.Y / ViewerImage.ActualHeight, 0, 1);
            }

            _zoom = Math.Clamp(zoom, ImageZoom.Min, ImageZoom.Max);

            DpiScale dpi = VisualTreeHelper.GetDpi(this);
            ViewerImage.Width = _image.PixelWidth / dpi.DpiScaleX * _zoom;
            ViewerImage.Height = _image.PixelHeight / dpi.DpiScaleY * _zoom;

            // Enlarged: keep pixels crisp (screenshots stay readable). Shrunk: smooth them.
            RenderOptions.SetBitmapScalingMode(ViewerImage,
                _zoom >= 1 ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);

            Scroller.UpdateLayout();
            Scroller.ScrollToHorizontalOffset(fractionX * ViewerImage.Width - viewportPoint.X);
            Scroller.ScrollToVerticalOffset(fractionY * ViewerImage.Height - viewportPoint.Y);

            ZoomText.Text = $"{Math.Round(_zoom * 100)}%";
            ViewerImage.Cursor = IsScrollable() ? Cursors.SizeAll : null;
        }

        private bool IsScrollable()
        {
            return Scroller.ExtentWidth > Scroller.ViewportWidth + 0.5
                || Scroller.ExtentHeight > Scroller.ViewportHeight + 0.5;
        }
    }
}
