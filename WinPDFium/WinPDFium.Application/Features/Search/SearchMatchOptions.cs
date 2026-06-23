namespace WinPDFium;

/// <summary>User-toggled search matching options (shared between the search box and the engine call).</summary>
public sealed class SearchMatchOptions
{
    public bool MatchCase { get; set; }

    public bool MatchWholeWord { get; set; }
}
