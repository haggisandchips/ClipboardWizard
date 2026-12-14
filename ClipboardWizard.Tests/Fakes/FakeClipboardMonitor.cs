using ClipboardWizard.Service;

namespace ClipboardWizard.Tests.Fakes
{
    internal class FakeClipboardMonitor : IClipboardMonitor
    {
        public event EventHandler<ClipboardContent>? ContentCopied;

        private ClipboardContent? _currentContent;

        public ClipboardContent? CurrentContent
        {
            get
            {
                CurrentContentReads++;
                return _currentContent;
            }
            set => _currentContent = value;
        }

        /// <summary>How many times CurrentContent was read - the expensive clipboard read.</summary>
        public int CurrentContentReads { get; private set; }

        public bool ContainsImage => _currentContent is { Type: ClipboardContentType.Image, ImageData.Length: > 0 };

        public void RaiseTextCopied(string text)
        {
            ClipboardContent content = new() { Type = ClipboardContentType.Text, Text = text };
            CurrentContent = content;
            ContentCopied?.Invoke(this, content);
        }

        public void RaiseImageCopied(byte[] imageData)
        {
            ClipboardContent content = new() { Type = ClipboardContentType.Image, ImageData = imageData };
            CurrentContent = content;
            ContentCopied?.Invoke(this, content);
        }
    }
}
