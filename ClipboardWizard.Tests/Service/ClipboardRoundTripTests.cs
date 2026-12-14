using ClipboardWizard.Model;
using ClipboardWizard.Service;
using ClipboardWizard.Tests.Support;
using ClipboardWizard.ViewModel.Command;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Threading;
using Xunit.Abstractions;
using WK.Libraries.SharpClipboardNS;
using ContentTypes = WK.Libraries.SharpClipboardNS.SharpClipboard.ContentTypes;

namespace ClipboardWizard.Tests.Service
{
    /// <summary>
    /// Copy and paste of images through the real Windows clipboard, the way other apps and
    /// this one use it. Opt-in (see ClipboardFactAttribute) because they overwrite the
    /// clipboard. The guarantee they check: an image snippet copied back from its tile reads
    /// back byte-identical - through Paste/CurrentContent and through the clipboard-changed
    /// event alike - so its tile stays Active instead of going Inactive.
    /// </summary>
    public class ClipboardRoundTripTests
    {
        private readonly ITestOutputHelper _output;

        public ClipboardRoundTripTests(ITestOutputHelper output)
        {
            _output = output;
        }

        [ClipboardFact]
        public void BitmapOnlySource_PastedTileMatchesItsOwnCopy()
        {
            RunSta(() =>
            {
                SetClipboard(BitmapOnly());
                Assert.True(ClipboardImage.IsOnClipboard());
                byte[] stored = Paste();
                ClickTile(stored);

                Assert.Equal(stored, SharpClipboardMonitor.ReadCurrentContent()?.ImageData);
                Assert.Equal(stored, EventImage(ContentTypes.Image));
            });
        }

        [ClipboardFact]
        public void PngSource_PasteKeepsTransparency_AndTileMatchesItsOwnCopy()
        {
            RunSta(() =>
            {
                byte[] png = TestImages.HalfTransparentPng();

                SetClipboard(PngAndBitmap(png));
                Assert.True(ClipboardImage.IsOnClipboard());
                byte[] stored = Paste();

                Assert.Equal(png, stored);
                Assert.Equal([128, 255], TestImages.Alphas(stored));

                ClickTile(stored);

                Assert.Equal(stored, SharpClipboardMonitor.ReadCurrentContent()?.ImageData);
                Assert.Equal(stored, EventImage(ContentTypes.Image));

                // What another app pasting the tile's copy gets: the transparent PNG, and a bitmap.
                IDataObject offered = Clipboard.GetDataObject();
                byte[] offeredPng = ClipboardImage.TrimToPng(((MemoryStream)offered.GetData(ClipboardImage.PngFormat, false)).ToArray());
                Assert.Equal([128, 255], TestImages.Alphas(offeredPng));
                Assert.True(Clipboard.ContainsImage());
            });
        }

        [ClipboardFact]
        public void PngOnlySource_IsReadAsImage_AndTileMatchesItsOwnCopy()
        {
            RunSta(() =>
            {
                byte[] png = TestImages.HalfTransparentPng();

                SetClipboard(PngOnly(png));
                Assert.True(ClipboardImage.IsOnClipboard());

                Assert.Equal(png, SharpClipboardMonitor.ReadCurrentContent()?.ImageData);
                Assert.Equal(png, EventImage(ContentTypes.Other));

                byte[] stored = Paste();
                ClickTile(stored);

                Assert.Equal(stored, SharpClipboardMonitor.ReadCurrentContent()?.ImageData);
                Assert.Equal(stored, EventImage(ContentTypes.Image));
            });
        }

        [ClipboardFact]
        public void TextOnly_IsNotAnImage()
        {
            RunSta(() =>
            {
                Clipboard.SetDataObject("hello", true);

                Assert.False(ClipboardImage.IsOnClipboard());
                Assert.Equal(new ClipboardContent { Type = ClipboardContentType.Text, Text = "hello" }, SharpClipboardMonitor.ReadCurrentContent());
            });
        }

        [ClipboardFact]
        public void SnippetEncodedByOldEventPath_MatchesItsOwnCopy()
        {
            // Before the event path shared CurrentContent's reader, auto-recorded images were
            // PNG-encoded from a System.Drawing image instead - those snippets must match too.
            RunSta(() =>
            {
                using System.Drawing.Bitmap gdiBitmap = new(TestImages.Width, TestImages.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
                byte[] stored = ImageCodec.EncodePng(gdiBitmap);

                ClickTile(stored);

                Assert.Equal(stored, EventImage(ContentTypes.Image));
            });
        }

        /// <summary>
        /// The whole path with a real SharpClipboard raising its own events on a message loop,
        /// as in the app. Each step must raise at least one clipboard-changed event, and every
        /// event must carry what the step put there: after an external copy, exactly what Paste
        /// reads (so Recording saves the same bytes and doesn't duplicate a pasted snippet);
        /// after a tile click, exactly the snippet (so its tile goes Active). One SharpClipboard
        /// for all of it: its hidden window crashes the test host if instances come and go.
        /// </summary>
        [ClipboardFact]
        public void RealEvents_MatchWhatEachCopyPutOnTheClipboard()
        {
            byte[] png = TestImages.HalfTransparentPng();
            byte[] stored = [];
            List<(string Label, Action Act, Func<ClipboardContent?> Expected)> steps = [];

            foreach ((string name, Func<DataObject> create) in new (string, Func<DataObject>)[]
            {
                ("bitmap only", BitmapOnly),
                ("PNG and bitmap", () => PngAndBitmap(png)),
                ("PNG only", () => PngOnly(png))
            })
            {
                steps.Add(($"{name}: external copy", () => SetClipboard(create()), SharpClipboardMonitor.ReadCurrentContent));
                steps.Add(($"{name}: paste, click the new tile", () => ClickTile(stored = Paste()), () => ImageContent(stored)));
            }

            // Tiles clicked in turn, coming back to one already clicked: each click must still
            // register as a clipboard change.
            steps.Add(("click image tile", () => ClickTile(png), () => ImageContent(png)));
            steps.Add(("click text tile", () => ClickTextTile("A B C"), () => TextContent("A B C")));
            steps.Add(("click the same image tile again", () => ClickTile(png), () => ImageContent(png)));
            steps.Add(("click the same text tile again", () => ClickTextTile("A B C"), () => TextContent("A B C")));

            List<(string Label, ClipboardContent? Expected, List<ClipboardContent> Events)> results = RunWithRealEvents(steps);

            foreach (var result in results)
            {
                _output.WriteLine($"{result.Label}: expected {Describe(result.Expected)}; events [{string.Join(", ", result.Events.Select(e => $"{Describe(e)} {(Same(e, result.Expected) ? "match" : "MISMATCH")}"))}]");
            }

            Assert.Equal(steps.Count, results.Count);
            Assert.All(results, result =>
            {
                Assert.NotNull(result.Expected);
                Assert.NotEmpty(result.Events);
                Assert.All(result.Events, content => Assert.True(Same(content, result.Expected), $"{result.Label}: event {Describe(content)}, expected {Describe(result.Expected)}"));
            });
        }

        /// <summary>
        /// Runs each step a second apart on a message loop (SharpClipboard starts monitoring on
        /// a timer of its own, and each copy's notifications need time to arrive), collecting
        /// the ContentCopied events each step raised and its expected content at the step's end.
        /// </summary>
        private static List<(string Label, ClipboardContent? Expected, List<ClipboardContent> Events)> RunWithRealEvents(
            List<(string Label, Action Act, Func<ClipboardContent?> Expected)> steps)
        {
            List<(string, ClipboardContent?, List<ClipboardContent>)> results = [];

            RunSta(() =>
            {
                SharpClipboard sharpClipboard = new();
                SharpClipboardMonitor monitor = new(sharpClipboard);
                List<ClipboardContent> events = [];
                monitor.ContentCopied += (_, content) => events.Add(content);

                Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
                Exception? error = null;
                int next = 0;

                DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1) };
                timer.Tick += (_, _) =>
                {
                    try
                    {
                        if (next > 0)
                        {
                            var previous = steps[next - 1];
                            results.Add((previous.Label, previous.Expected(), [.. events]));
                        }

                        events.Clear();
                        if (next == steps.Count)
                        {
                            timer.Stop();
                            dispatcher.InvokeShutdown();
                            return;
                        }

                        steps[next++].Act();
                    }
                    catch (Exception ex)
                    {
                        error = ex;
                        timer.Stop();
                        dispatcher.InvokeShutdown();
                    }
                };

                timer.Start();
                Dispatcher.Run();
                monitor.Dispose();
                sharpClipboard.MonitorClipboard = false;

                if (error != null)
                {
                    ExceptionDispatchInfo.Capture(error).Throw();
                }
            });

            return results;
        }

        private static ClipboardContent ImageContent(byte[] png) => new() { Type = ClipboardContentType.Image, ImageData = png };

        private static ClipboardContent TextContent(string text) => new() { Type = ClipboardContentType.Text, Text = text };

        private static bool Same(ClipboardContent? a, ClipboardContent? b)
        {
            return a != null && b != null && a.Type == b.Type && a.Text == b.Text
                && (a.ImageData ?? []).AsSpan().SequenceEqual(b.ImageData ?? []);
        }

        private static string Describe(ClipboardContent? content)
        {
            return content switch
            {
                null => "nothing",
                { Type: ClipboardContentType.Text } => $"text \"{content.Text}\"",
                _ => $"image {content.ImageData?.Length ?? 0}B"
            };
        }

        private static DataObject BitmapOnly()
        {
            DataObject data = new();
            data.SetImage(TestImages.HalfTransparent());
            return data;
        }

        private static DataObject PngAndBitmap(byte[] png)
        {
            DataObject data = PngOnly(png);
            data.SetImage(TestImages.HalfTransparent());
            return data;
        }

        private static DataObject PngOnly(byte[] png)
        {
            DataObject data = new();
            data.SetData(ClipboardImage.PngFormat, new MemoryStream(png), false);
            return data;
        }

        private static void SetClipboard(DataObject data)
        {
            Clipboard.SetDataObject(data, true);
        }

        /// <summary>What the Paste button stores.</summary>
        private static byte[] Paste()
        {
            ClipboardContent? content = SharpClipboardMonitor.ReadCurrentContent();
            Assert.Equal(ClipboardContentType.Image, content?.Type);
            return content!.ImageData;
        }

        /// <summary>What clicking a text snippet's tile puts on the clipboard.</summary>
        private static void ClickTextTile(string text)
        {
            CopyCommand.SetClipboard(new Snippet { Type = SnippetType.Text, Content = text });
        }

        /// <summary>What clicking an image snippet's tile puts on the clipboard.</summary>
        private static void ClickTile(byte[] stored)
        {
            CopyCommand.SetClipboard(new Snippet { Type = SnippetType.Image, ImageData = stored });
        }

        /// <summary>
        /// What the clipboard-changed handler raises for an event of this type. The event's own
        /// image is passed as a System.Drawing bitmap, as SharpClipboard does, to show it's ignored.
        /// </summary>
        private static byte[]? EventImage(ContentTypes contentType)
        {
            using System.Drawing.Bitmap eventImage = new(1, 1);
            return SharpClipboardMonitor.ToContent(contentType, eventImage)?.ImageData;
        }

        private static void RunSta(Action action)
        {
            Exception? error = null;
            Thread thread = new(() =>
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    error = ex;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();

            if (error != null)
            {
                ExceptionDispatchInfo.Capture(error).Throw();
            }
        }
    }
}
