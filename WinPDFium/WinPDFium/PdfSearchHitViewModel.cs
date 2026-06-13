namespace WinPDFium;

internal sealed class PdfSearchHitViewModel
{
    public PdfSearchHitViewModel(int ordinal, int pageIndex, int startIndex, int length)
    {
        Ordinal = ordinal;
        PageIndex = pageIndex;
        StartIndex = startIndex;
        Length = length;
        PageLabel = $"第 {pageIndex + 1} 页";
        Summary = $"第 {ordinal + 1} 处匹配";
    }

    public int Ordinal { get; }

    public int PageIndex { get; }

    public int StartIndex { get; }

    public int Length { get; }

    public string PageLabel { get; }

    public string Summary { get; }
}
