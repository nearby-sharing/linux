namespace NearShare;

public sealed class AboutDialog
{
    private AboutDialog()
    {
    }

    public static Adw.AboutDialog Instance { get; } =
        (Adw.AboutDialog?)Utils.LoadUI<AboutDialog>("AboutDialog.ui").GetObject("AboutDialog")
        ?? throw new InvalidOperationException("Could not load AboutDialog");
}