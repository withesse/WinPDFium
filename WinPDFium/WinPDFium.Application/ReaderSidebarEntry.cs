namespace WinPDFium;

public interface IReaderSidebarEntry
{
    string Title { get; }

    int PageIndex { get; }

    int Level { get; }
}

public sealed record ReaderSidebarEntry(
    string Title,
    int PageIndex,
    int Level = 0,
    string? Summary = null) : IReaderSidebarEntry;
