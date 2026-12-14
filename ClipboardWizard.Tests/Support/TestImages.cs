using ClipboardWizard.Service;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ClipboardWizard.Tests.Support
{
    /// <summary>Small generated images for the clipboard image tests.</summary>
    internal static class TestImages
    {
        public const int Width = 40;
        public const int Height = 30;

        /// <summary>Left half opaque, right half 50% transparent.</summary>
        public static BitmapSource HalfTransparent()
        {
            byte[] pixels = new byte[Width * Height * 4];
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int i = (y * Width + x) * 4;
                    pixels[i] = (byte)(x * 6);
                    pixels[i + 1] = (byte)(y * 8);
                    pixels[i + 2] = 200;
                    pixels[i + 3] = x < Width / 2 ? (byte)255 : (byte)128;
                }
            }

            BitmapSource bitmap = BitmapSource.Create(Width, Height, 96, 96, PixelFormats.Bgra32, null, pixels, Width * 4);
            bitmap.Freeze();
            return bitmap;
        }

        public static byte[] HalfTransparentPng() => ImageCodec.EncodePng(HalfTransparent());

        /// <summary>The distinct alpha values in a PNG's pixels, smallest first.</summary>
        public static byte[] Alphas(byte[] png)
        {
            FormatConvertedBitmap converted = new(ImageCodec.DecodeToBitmapImage(png), PixelFormats.Bgra32, null, 0);
            byte[] pixels = new byte[converted.PixelWidth * converted.PixelHeight * 4];
            converted.CopyPixels(pixels, converted.PixelWidth * 4, 0);
            return Enumerable.Range(0, pixels.Length / 4).Select(i => pixels[i * 4 + 3]).Distinct().Order().ToArray();
        }
    }
}
