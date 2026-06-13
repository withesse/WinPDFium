using System;
using System.Net;
using WinPDFium.Pdf;
using Xunit;

namespace WinPDFium.Tests;

public sealed class HttpRangeErrorMessagesTests
{
    [Fact]
    public void LengthUnavailable_IncludesRemoteHost()
    {
        string message = HttpRangeErrorMessages.LengthUnavailable(new Uri("https://example.com/sample.pdf"));

        Assert.Contains("example.com", message);
    }

    [Fact]
    public void RangeSupportRequired_IncludesRemoteHost()
    {
        string message = HttpRangeErrorMessages.RangeSupportRequired(new Uri("https://cdn.example.com/sample.pdf"));

        Assert.Contains("cdn.example.com", message);
        Assert.Contains("Range", message);
    }

    [Fact]
    public void PartialContentRequired_IncludesRemoteHostAndStatusCode()
    {
        string message = HttpRangeErrorMessages.PartialContentRequired(
            new Uri("https://example.com/sample.pdf"),
            HttpStatusCode.OK);

        Assert.Contains("example.com", message);
        Assert.Contains("206", message);
        Assert.Contains("200", message);
    }
}
