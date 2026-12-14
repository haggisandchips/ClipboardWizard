using System;
using System.Runtime.InteropServices;
using System.Windows;
using WK.Libraries.SharpClipboardNS;

namespace ClipboardWizard.Service
{
    /// <summary>
    /// Adapts the third-party SharpClipboard monitor to IClipboardMonitor so the rest of the
    /// app only depends on our own, easily-fakeable abstraction, and only knows about the
    /// content types we actually support (text, image) rather than SharpClipboard's full set.
    /// </summary>
    public class SharpClipboardMonitor : IClipboardMonitor, IDisposable
    {
        private readonly SharpClipboard _clipboard;

        public event EventHandler<ClipboardContent> ContentCopied;

        public SharpClipboardMonitor(SharpClipboard clipboard)
        {
            _clipboard = clipboard;
            _clipboard.ClipboardChanged += OnClipboardChanged;
        }

        /// <summary>
        /// Queries the OS clipboard directly rather than SharpClipboard's ClipboardText/
        /// ClipboardImage properties - those turned out to be last-seen-per-format caches,
        /// not live state, so ClipboardText kept reporting stale text after copying an image
        /// over it. Image is checked first: a plain "copy image" action is what this exists
        /// to fix, and apps that copy both rarely mean for the text to win.
        /// </summary>
        public ClipboardContent CurrentContent => ReadCurrentContent();

        public bool ContainsImage
        {
            get
            {
                try
                {
                    return ClipboardImage.IsOnClipboard();
                }
                catch (COMException)
                {
                    // Backs CanExecute checks, which must never throw - see CurrentContent.
                    return false;
                }
            }
        }

        internal static ClipboardContent ReadCurrentContent()
        {
            try
            {
                ClipboardContent image = ReadImage();
                if (image != null)
                {
                    return image;
                }

                if (Clipboard.ContainsText())
                {
                    string text = Clipboard.GetText();
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        return new ClipboardContent { Type = ClipboardContentType.Text, Text = text };
                    }
                }
            }
            catch (COMException)
            {
                // The clipboard is a shared OS resource that can be transiently locked by
                // another process. This getter backs CanExecute checks, which must never
                // throw, so treat that the same as "nothing available right now".
            }

            return null;
        }

        private static ClipboardContent ReadImage()
        {
            // The format check is nearly free; reading the data object isn't.
            if (!ClipboardImage.IsOnClipboard())
            {
                return null;
            }

            byte[] png = ClipboardImage.Read(Clipboard.GetDataObject());
            return png == null ? null : new ClipboardContent { Type = ClipboardContentType.Image, ImageData = png };
        }

        private void OnClipboardChanged(object sender, SharpClipboard.ClipboardChangedEventArgs e)
        {
            ClipboardContent content;
            try
            {
                content = ToContent(e.ContentType, e.Content);
            }
            catch (COMException ex)
            {
                // Background path with no user action to report through (see CLAUDE.md), and
                // throwing here would go back into SharpClipboard's window procedure.
                Logger.LogError(nameof(OnClipboardChanged), ex);
                return;
            }

            if (content != null)
            {
                ContentCopied?.Invoke(this, content);
            }
        }

        /// <summary>
        /// Images ignore the event's own image and re-read the clipboard through the same
        /// path as CurrentContent: SharpClipboard hands over a System.Drawing image with its
        /// alpha channel dropped, whose PNG encoding never byte-matches what Paste stored, so
        /// a pasted image's tile went Inactive as soon as it was copied back. "Other" is read
        /// too, for apps that only put PNG data (which SharpClipboard doesn't count as an
        /// image) on the clipboard.
        /// </summary>
        internal static ClipboardContent ToContent(SharpClipboard.ContentTypes contentType, object content)
        {
            return contentType switch
            {
                SharpClipboard.ContentTypes.Text => new ClipboardContent
                {
                    Type = ClipboardContentType.Text,
                    Text = content?.ToString() ?? string.Empty
                },
                SharpClipboard.ContentTypes.Image or SharpClipboard.ContentTypes.Other => ReadImage(),
                _ => null
            };
        }

        public void Dispose()
        {
            _clipboard.ClipboardChanged -= OnClipboardChanged;
        }
    }
}
