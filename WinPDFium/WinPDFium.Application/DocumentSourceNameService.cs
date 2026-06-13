using System;
using System.IO;
using WinPDFium.Pdf;

namespace WinPDFium;

public static class DocumentSourceNameService
{
    public static string GetDisplayName(string source)
    {
        if (HttpRangePdfSource.IsSupportedSource(source) &&
            Uri.TryCreate(source, UriKind.Absolute, out Uri? uri))
        {
            string name = Path.GetFileName(uri.LocalPath);
            return string.IsNullOrWhiteSpace(name)
                ? uri.Host
                : Uri.UnescapeDataString(name);
        }

        return Path.GetFileName(source);
    }
}
