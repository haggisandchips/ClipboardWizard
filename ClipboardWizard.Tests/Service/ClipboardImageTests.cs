using ClipboardWizard.Service;
using ClipboardWizard.Tests.Support;
using System.Windows;

namespace ClipboardWizard.Tests.Service
{
    /// <summary>
    /// Read/CreateDataObject against in-memory data objects - no OS clipboard involved. See
    /// ClipboardRoundTripTests for the same paths through the real clipboard.
    /// </summary>
    public class ClipboardImageTests
    {
        [Fact]
        public void Read_TakesPngFormatVerbatim_OverBitmap()
        {
            byte[] png = TestImages.HalfTransparentPng();
            DataObject data = new();
            data.SetData(ClipboardImage.PngFormat, new MemoryStream(png), false);
            data.SetImage(TestImages.HalfTransparent());

            Assert.Equal(png, ClipboardImage.Read(data));
        }

        [Fact]
        public void Read_EncodesBitmap_WhenThereIsNoPng()
        {
            DataObject data = new();
            data.SetImage(TestImages.HalfTransparent());

            byte[]? read = ClipboardImage.Read(data);

            Assert.Equal(ImageCodec.EncodePng(TestImages.HalfTransparent()), read);
        }

        [Fact]
        public void Read_FallsBackToBitmap_WhenPngFormatIsNotAPng()
        {
            DataObject data = new();
            data.SetData(ClipboardImage.PngFormat, new MemoryStream([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12]), false);
            data.SetImage(TestImages.HalfTransparent());

            Assert.Equal(ImageCodec.EncodePng(TestImages.HalfTransparent()), ClipboardImage.Read(data));
        }

        [Fact]
        public void Read_ReturnsNull_ForTextOnlyOrNoData()
        {
            DataObject data = new();
            data.SetText("hello");

            Assert.Null(ClipboardImage.Read(data));
            Assert.Null(ClipboardImage.Read(null));
        }

        [Fact]
        public void Read_DropsBytesAfterIend()
        {
            byte[] png = TestImages.HalfTransparentPng();
            DataObject data = new();
            data.SetData(ClipboardImage.PngFormat, new MemoryStream([.. png, 0, 0, 0, 0]), false);

            Assert.Equal(png, ClipboardImage.Read(data));
        }

        [Fact]
        public void TrimToPng_RejectsTruncatedPng()
        {
            byte[] png = TestImages.HalfTransparentPng();

            Assert.Null(ClipboardImage.TrimToPng(png[..^20]));
            Assert.Null(ClipboardImage.TrimToPng(png[..8]));
        }

        [Fact]
        public void CreateDataObject_OffersPngAndBitmap_AndReadsBackIdentical()
        {
            byte[] png = TestImages.HalfTransparentPng();

            DataObject data = ClipboardImage.CreateDataObject(png);

            Assert.True(data.GetDataPresent(ClipboardImage.PngFormat, false));
            Assert.True(data.GetDataPresent(DataFormats.Bitmap));
            Assert.Equal(png, ClipboardImage.Read(data));
        }

        [Fact]
        public void CreateDataObject_KeepsTransparencyInPng()
        {
            DataObject data = ClipboardImage.CreateDataObject(TestImages.HalfTransparentPng());

            byte[] offered = ((MemoryStream)data.GetData(ClipboardImage.PngFormat, false)).ToArray();

            Assert.Equal([128, 255], TestImages.Alphas(offered));
        }

        [Fact]
        public void CreateDataObject_ReturnsNull_ForNoImage()
        {
            Assert.Null(ClipboardImage.CreateDataObject(null));
            Assert.Null(ClipboardImage.CreateDataObject([]));
        }
    }
}
