using System;
using System.Net;

namespace WinPDFium.Pdf;

public static class HttpRangeErrorMessages
{
    public static string InvalidSource()
    {
        return "Source must be an HTTP or HTTPS URI.";
    }

    public static string LengthUnavailable(Uri uri)
    {
        return $"Remote PDF length could not be determined for {uri.Host}.";
    }

    public static string FileTooLarge()
    {
        return "Remote PDF files larger than 4GB are not supported by the current PDFium callback ABI.";
    }

    public static string RangeSupportRequired(Uri uri)
    {
        return $"Remote PDF server must support HTTP Range requests: {uri.Host}.";
    }

    public static string PartialContentRequired(Uri uri, HttpStatusCode statusCode)
    {
        return $"Remote PDF server did not return HTTP 206 for a range request: {uri.Host} returned {(int)statusCode}.";
    }
}
