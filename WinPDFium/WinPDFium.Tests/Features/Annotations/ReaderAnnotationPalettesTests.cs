using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderAnnotationPalettesTests
{
    [Fact]
    public void Default_UsesReaderAnnotationBrushes()
    {
        ReaderAnnotationPalette palette = ReaderAnnotationPalettes.Default;

        Assert.Equal("#76FFE05C", palette.Highlight.Fill);
        Assert.Equal("#B4DAA600", palette.Highlight.Stroke);
        Assert.Equal("#2AC42B1C", palette.Ink.Fill);
        Assert.Equal("#FFC42B1C", palette.Ink.Stroke);
        Assert.Equal("#420067C0", palette.TextSelectionPreview.Fill);
        Assert.Equal("#820067C0", palette.TextSelectionPreview.Stroke);
        Assert.Equal("#EEE2F2FF", palette.Comment.Fill);
        Assert.Equal("#FF0067C0", palette.Comment.Stroke);
    }

    [Fact]
    public void TextSelectionKind_UsesReaderText()
    {
        Assert.Equal("文本选择", ReaderAnnotationKinds.TextSelection);
    }
}
