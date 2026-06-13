namespace WinPDFium;

public sealed record ReaderAnnotationBrushPalette(
    string Fill,
    string Stroke);

public sealed record ReaderAnnotationPalette(
    ReaderAnnotationBrushPalette Highlight,
    ReaderAnnotationBrushPalette Ink,
    ReaderAnnotationBrushPalette TextSelectionPreview,
    ReaderAnnotationBrushPalette Comment);

public static class ReaderAnnotationPalettes
{
    public static ReaderAnnotationPalette Default { get; } = new(
        Highlight: new ReaderAnnotationBrushPalette(
            Fill: "#76FFE05C",
            Stroke: "#B4DAA600"),
        Ink: new ReaderAnnotationBrushPalette(
            Fill: "#2AC42B1C",
            Stroke: "#FFC42B1C"),
        TextSelectionPreview: new ReaderAnnotationBrushPalette(
            Fill: "#420067C0",
            Stroke: "#820067C0"),
        Comment: new ReaderAnnotationBrushPalette(
            Fill: "#EEE2F2FF",
            Stroke: "#FF0067C0"));
}
