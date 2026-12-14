namespace ClipboardWizard.Tests.Support
{
    /// <summary>
    /// A test that uses the real Windows clipboard. These overwrite whatever is on it, and a
    /// CI runner may have no usable clipboard, so they are skipped unless the environment
    /// variable CLIPBOARDWIZARD_CLIPBOARD_TESTS is 1.
    /// </summary>
    public sealed class ClipboardFactAttribute : FactAttribute
    {
        public const string EnvironmentVariable = "CLIPBOARDWIZARD_CLIPBOARD_TESTS";

        public ClipboardFactAttribute()
        {
            if (Environment.GetEnvironmentVariable(EnvironmentVariable) != "1")
            {
                Skip = $"Uses the real clipboard; set {EnvironmentVariable}=1 to run.";
            }
        }
    }
}
