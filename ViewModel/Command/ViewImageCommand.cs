using ClipboardWizard.Model;
using System;
using System.Windows.Input;

namespace ClipboardWizard.ViewModel.Command
{
    public class ViewImageCommand : ICommand
    {
        private readonly SnippetViewModel _snippetViewModel;

        public ViewImageCommand(SnippetViewModel snippetViewModel)
        {
            _snippetViewModel = snippetViewModel;
        }

        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        // Only image snippets have anything to view - text snippets' tiles hide the button.
        public bool CanExecute(object parameter)
        {
            Snippet snippet = _snippetViewModel.Snippet;
            return snippet.Type == SnippetType.Image && snippet.ImageData is { Length: > 0 };
        }

        public void Execute(object parameter)
        {
            try
            {
                _snippetViewModel.ShowImageViewer();
            }
            catch (Exception ex)
            {
                CommandErrorHandler.Handle(nameof(ViewImageCommand), ex);
            }
        }
    }
}
