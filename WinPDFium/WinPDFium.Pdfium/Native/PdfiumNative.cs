using System;
using System.Runtime.InteropServices;

namespace WinPDFium.Native;

internal static class PdfiumNative
{
    private const string Pdfium = "pdfium.dll";

    public const int FPDF_ANNOT = 0x01;
    public const int FPDF_LCD_TEXT = 0x02;
    public const int FPDFBitmap_BGRA = 4;
    public const int FPDF_RENDER_READY = 0;
    public const int FPDF_RENDER_TOBECONTINUED = 1;
    public const int FPDF_RENDER_DONE = 2;
    public const int FPDF_RENDER_FAILED = 3;
    public const int FPDF_ANNOT_TEXT = 1;
    public const int FPDF_ANNOT_HIGHLIGHT = 9;
    public const int FPDF_ANNOT_INK = 15;
    public const int FPDF_ANNOT_FLAG_PRINT = 1 << 2;
    public const int FPDFANNOT_COLORTYPE_Color = 0;
    public const uint FPDF_NO_INCREMENTAL = 1 << 1;

    // FPDFText_FindStart match flags.
    public const uint FPDF_MATCHCASE = 0x00000001;
    public const uint FPDF_MATCHWHOLEWORD = 0x00000002;

    // FPDFAction_GetType action kinds.
    public const uint PDFACTION_GOTO = 1;
    public const uint PDFACTION_URI = 3;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int FpdfWriteBlockDelegate(IntPtr self, IntPtr data, uint size);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int FpdfGetBlockDelegate(IntPtr param, uint position, IntPtr buffer, uint size);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int FpdfNeedToPauseNowDelegate(IntPtr pause);

    [StructLayout(LayoutKind.Sequential)]
    public struct FpdfFileAccess
    {
        public uint FileLen;
        public IntPtr GetBlock;
        public IntPtr Param;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FpdfFileWrite
    {
        public int Version;
        public IntPtr WriteBlock;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FpdfRectF
    {
        public float Left;
        public float Top;
        public float Right;
        public float Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FpdfMatrix
    {
        public float A;
        public float B;
        public float C;
        public float D;
        public float E;
        public float F;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct IfsdkPause
    {
        public int Version;
        public IntPtr NeedToPauseNow;
        public IntPtr User;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FpdfPointF
    {
        public float X;
        public float Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FpdfQuadPointsF
    {
        public float X1;
        public float Y1;
        public float X2;
        public float Y2;
        public float X3;
        public float Y3;
        public float X4;
        public float Y4;
    }

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern void FPDF_InitLibrary();

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern void FPDF_DestroyLibrary();

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr FPDF_LoadMemDocument(
        IntPtr data_buf,
        int size,
        IntPtr password);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr FPDF_LoadDocument(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string file_path,
        IntPtr password);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr FPDF_LoadCustomDocument(
        IntPtr fileAccess,
        IntPtr password);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern void FPDF_CloseDocument(IntPtr document);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern uint FPDF_GetLastError();

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern int FPDF_GetPageCount(IntPtr document);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr FPDF_LoadPage(
        IntPtr document,
        int page_index);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern void FPDF_ClosePage(IntPtr page);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern double FPDF_GetPageWidth(IntPtr page);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern double FPDF_GetPageHeight(IntPtr page);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr FPDFBitmap_CreateEx(
        int width,
        int height,
        int format,
        IntPtr first_scan,
        int stride);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern void FPDFBitmap_FillRect(
        IntPtr bitmap,
        int left,
        int top,
        int width,
        int height,
        uint color);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern void FPDF_RenderPageBitmap(
        IntPtr bitmap,
        IntPtr page,
        int start_x,
        int start_y,
        int size_x,
        int size_y,
        int rotate,
        int flags);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern void FPDF_RenderPageBitmapWithMatrix(
        IntPtr bitmap,
        IntPtr page,
        ref FpdfMatrix matrix,
        ref FpdfRectF clipping,
        int flags);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern int FPDF_RenderPageBitmap_Start(
        IntPtr bitmap,
        IntPtr page,
        int start_x,
        int start_y,
        int size_x,
        int size_y,
        int rotate,
        int flags,
        ref IfsdkPause pause);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern int FPDF_RenderPage_Continue(
        IntPtr page,
        ref IfsdkPause pause);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern void FPDF_RenderPage_Close(IntPtr page);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern void FPDFBitmap_Destroy(IntPtr bitmap);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr FPDFText_LoadPage(IntPtr page);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern void FPDFText_ClosePage(IntPtr text_page);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern int FPDFText_CountChars(IntPtr text_page);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    public static extern int FPDFText_GetText(
        IntPtr text_page,
        int start_index,
        int count,
        [Out, MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.U2)] char[] result);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern int FPDFText_CountRects(
        IntPtr text_page,
        int start_index,
        int count);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool FPDFText_GetRect(
        IntPtr text_page,
        int rect_index,
        out double left,
        out double top,
        out double right,
        out double bottom);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern int FPDFText_GetCharIndexAtPos(
        IntPtr text_page,
        double x,
        double y,
        double xTolerance,
        double yTolerance);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    public static extern IntPtr FPDFText_FindStart(
        IntPtr text_page,
        [MarshalAs(UnmanagedType.LPWStr)] string findwhat,
        uint flags,
        int start_index);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool FPDFText_FindNext(IntPtr handle);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern int FPDFText_GetSchResultIndex(IntPtr handle);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern int FPDFText_GetSchCount(IntPtr handle);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern void FPDFText_FindClose(IntPtr handle);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr FPDFBookmark_GetFirstChild(
        IntPtr document,
        IntPtr bookmark);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr FPDFBookmark_GetNextSibling(
        IntPtr document,
        IntPtr bookmark);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern uint FPDFBookmark_GetTitle(
        IntPtr bookmark,
        [Out, MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.U2)] char[] buffer,
        uint buflen);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr FPDFBookmark_GetDest(
        IntPtr document,
        IntPtr bookmark);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr FPDFBookmark_GetAction(IntPtr bookmark);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr FPDFAction_GetDest(
        IntPtr document,
        IntPtr action);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern int FPDFDest_GetDestPageIndex(
        IntPtr document,
        IntPtr dest);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr FPDFPage_CreateAnnot(
        IntPtr page,
        int subtype);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern void FPDFPage_CloseAnnot(IntPtr annot);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool FPDFAnnot_SetRect(
        IntPtr annot,
        ref FpdfRectF rect);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool FPDFAnnot_SetColor(
        IntPtr annot,
        int colorType,
        uint r,
        uint g,
        uint b,
        uint a);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool FPDFAnnot_AppendAttachmentPoints(
        IntPtr annot,
        ref FpdfQuadPointsF quadPoints);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern int FPDFAnnot_AddInkStroke(
        IntPtr annot,
        [In] FpdfPointF[] points,
        UIntPtr pointCount);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool FPDFAnnot_SetBorder(
        IntPtr annot,
        float horizontalRadius,
        float verticalRadius,
        float borderWidth);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool FPDFAnnot_SetStringValue(
        IntPtr annot,
        [MarshalAs(UnmanagedType.LPStr)] string key,
        [MarshalAs(UnmanagedType.LPWStr)] string value);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool FPDFAnnot_SetFlags(
        IntPtr annot,
        int flags);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool FPDF_SaveAsCopy(
        IntPtr document,
        ref FpdfFileWrite fileWrite,
        uint flags);

    // Document metadata. tag is one of: Title, Author, Subject, Keywords, Creator, Producer,
    // CreationDate, ModDate. Writes UTF-16LE into buffer, returns the byte count incl the NUL.
    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    public static extern uint FPDF_GetMetaText(
        IntPtr document,
        [MarshalAs(UnmanagedType.LPStr)] string tag,
        [Out, MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.U2)] char[]? buffer,
        uint buflen);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool FPDF_GetFileVersion(IntPtr document, out int fileVersion);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern uint FPDF_GetDocPermissions(IntPtr document);

    // Link navigation.
    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr FPDFLink_GetLinkAtPoint(IntPtr page, double x, double y);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr FPDFLink_GetDest(IntPtr document, IntPtr link);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr FPDFLink_GetAction(IntPtr link);

    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern uint FPDFAction_GetType(IntPtr action);

    // Writes the URI (7-bit ASCII byte string) into buffer, returns byte count incl the NUL.
    [DllImport(Pdfium, CallingConvention = CallingConvention.Cdecl)]
    public static extern uint FPDFAction_GetURIPath(
        IntPtr document,
        IntPtr action,
        [Out] byte[]? buffer,
        uint buflen);
}
