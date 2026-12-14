using System;

namespace ClipboardWizard.Service
{
    public interface IClipboardMonitor
    {
        event EventHandler<ClipboardContent> ContentCopied;

        /// <summary>Null if the clipboard currently holds nothing in a supported format.</summary>
        ClipboardContent CurrentContent { get; }

        /// <summary>
        /// Whether the clipboard holds an image, judged from its formats alone - nearly free,
        /// unlike CurrentContent, which reads and PNG-encodes the whole image (tens of ms for
        /// a screenshot). For CanExecute checks, which WPF re-runs for every command after
        /// every click, key press and focus change.
        /// </summary>
        bool ContainsImage { get; }
    }
}
