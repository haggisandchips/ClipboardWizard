using System;
using System.Buffers.Binary;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace ClipboardWizard.Service
{
    /// <summary>
    /// The one place that reads snippet images off, and puts them back on, the clipboard.
    /// Every image read - the Paste button, Active/Inactive matching and auto-recording alike -
    /// goes through Read, so the same clipboard contents always produce the same bytes;
    /// matching compares bytes exactly, so two read paths that encode differently would leave
    /// a snippet never matching its own copy.
    /// </summary>
    public static class ClipboardImage
    {
        /// <summary>
        /// The registered clipboard format browsers, Office, Paint.NET and others use for PNG
        /// data. Unlike the standard Windows bitmap formats, which almost no app reads
        /// transparency from, it keeps an image's alpha channel.
        /// </summary>
        public const string PngFormat = "PNG";

        private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        /// <summary>
        /// Whether the clipboard holds a format Read takes an image from. Only asks Windows
        /// which formats are there, without opening the clipboard or reading any data.
        /// </summary>
        public static bool IsOnClipboard()
        {
            return Clipboard.ContainsData(PngFormat) || Clipboard.ContainsImage();
        }

        /// <summary>
        /// The image on the clipboard as PNG bytes, or null if there isn't one. A valid "PNG"
        /// format is taken verbatim (keeping transparency, and so that an image this app put
        /// there reads back byte-identical); otherwise the standard bitmap is PNG-encoded.
        /// </summary>
        public static byte[] Read(IDataObject data)
        {
            if (data == null)
            {
                return null;
            }

            byte[] png = ReadPngFormat(data);
            if (png != null)
            {
                return png;
            }

            if (data.GetDataPresent(DataFormats.Bitmap) && data.GetData(DataFormats.Bitmap) is BitmapSource bitmap)
            {
                return ImageCodec.EncodePng(bitmap);
            }

            return null;
        }

        /// <summary>
        /// Clipboard data for a snippet's PNG bytes: the PNG itself, for apps that read it (and
        /// for Read, so the snippet matches its own copy), plus a standard bitmap for apps that
        /// don't. Null if the bytes can't be decoded.
        /// </summary>
        public static DataObject CreateDataObject(byte[] png)
        {
            BitmapImage bitmap = ImageCodec.DecodeToBitmapImage(png);
            if (bitmap == null)
            {
                return null;
            }

            DataObject data = new();
            data.SetData(PngFormat, new MemoryStream(png), autoConvert: false);
            data.SetImage(bitmap);
            return data;
        }

        private static byte[] ReadPngFormat(IDataObject data)
        {
            if (!data.GetDataPresent(PngFormat, autoConvert: false))
            {
                return null;
            }

            byte[] bytes = data.GetData(PngFormat, autoConvert: false) switch
            {
                MemoryStream memoryStream => memoryStream.ToArray(),
                Stream stream => ReadAll(stream),
                byte[] array => array,
                _ => null
            };

            return TrimToPng(bytes);
        }

        private static byte[] ReadAll(Stream stream)
        {
            if (stream.CanSeek)
            {
                stream.Position = 0;
            }

            using MemoryStream copy = new();
            stream.CopyTo(copy);
            return copy.ToArray();
        }

        /// <summary>
        /// Walks the PNG's chunks to check it really is one (another app's data under the "PNG"
        /// name is otherwise trusted blindly) and drops anything after IEND. Clipboard memory
        /// blocks can be larger than the data written into them, so the same image could
        /// otherwise read back with different trailing bytes and stop matching.
        /// </summary>
        internal static byte[] TrimToPng(byte[] bytes)
        {
            if (bytes == null || bytes.Length < PngSignature.Length || !bytes.AsSpan(0, PngSignature.Length).SequenceEqual(PngSignature))
            {
                return null;
            }

            long offset = PngSignature.Length;
            bool first = true;

            // Each chunk is a 4-byte big-endian data length, a 4-byte type, the data and a 4-byte CRC.
            while (offset + 12 <= bytes.Length)
            {
                uint length = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan((int)offset, 4));
                ReadOnlySpan<byte> type = bytes.AsSpan((int)offset + 4, 4);
                long end = offset + 12 + length;

                if (end > bytes.Length || (first && !type.SequenceEqual("IHDR"u8)))
                {
                    return null;
                }

                if (type.SequenceEqual("IEND"u8))
                {
                    return end == bytes.Length ? bytes : bytes[..(int)end];
                }

                first = false;
                offset = end;
            }

            return null;
        }
    }
}
