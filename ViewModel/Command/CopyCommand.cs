using ClipboardWizard.Model;
using ClipboardWizard.Service;
using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Input;

namespace ClipboardWizard.ViewModel.Command
{
    public class CopyCommand : ICommand
    {
        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        public bool CanExecute(object parameter)
        {
            return true;
        }

        public void Execute(object parameter)
        {
            if (parameter is not SnippetViewModel snippetViewModel)
            {
                return;
            }

            // The clipboard is a shared OS resource that other processes can briefly hold a
            // lock on (e.g. antivirus scanners); one retry after a short delay clears the
            // vast majority of these without bothering the user.
            try
            {
                SetClipboard(snippetViewModel.Snippet);
            }
            catch (COMException)
            {
                try
                {
                    Thread.Sleep(100);
                    SetClipboard(snippetViewModel.Snippet);
                }
                catch (COMException ex)
                {
                    CommandErrorHandler.Handle(nameof(CopyCommand), ex);
                }
            }
        }

        internal static void SetClipboard(Snippet snippet)
        {
            if (snippet.Type == SnippetType.Image)
            {
                DataObject data = ClipboardImage.CreateDataObject(snippet.ImageData);
                if (data != null)
                {
                    // copy: true keeps the image on the clipboard after this app exits.
                    Clipboard.SetDataObject(data, true);
                }
            }
            else
            {
                Clipboard.SetDataObject(snippet.Content);
            }
        }
    }
}
