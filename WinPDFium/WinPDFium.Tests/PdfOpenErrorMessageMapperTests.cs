using System;
using System.IO;
using WinPDFium.Pdf;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PdfOpenErrorMessageMapperTests
{
    [Theory]
    [InlineData(2u, PdfLoadError.FileAccess)]
    [InlineData(3u, PdfLoadError.Format)]
    [InlineData(4u, PdfLoadError.Password)]
    [InlineData(5u, PdfLoadError.Security)]
    [InlineData(6u, PdfLoadError.Page)]
    [InlineData(0u, PdfLoadError.Unknown)]
    [InlineData(1u, PdfLoadError.Unknown)]
    [InlineData(99u, PdfLoadError.Unknown)]
    public void Classify_MapsNativeCodes(uint nativeCode, PdfLoadError expected)
    {
        Assert.Equal(expected, PdfDocumentLoadException.Classify(nativeCode));
    }

    [Fact]
    public void FromNativeError_PopulatesErrorAndCode()
    {
        PdfDocumentLoadException exception = PdfDocumentLoadException.FromNativeError(4, "context.");

        Assert.Equal(PdfLoadError.Password, exception.Error);
        Assert.Equal(4u, exception.NativeErrorCode);
        Assert.Contains("context.", exception.Message);
    }

    [Fact]
    public void LoadException_IsInvalidOperationException_ToPreserveFallback()
    {
        // The file -> in-memory load fallback catches InvalidOperationException; the typed
        // load exception must remain assignable to it so that fallback keeps working.
        var exception = new PdfDocumentLoadException(PdfLoadError.Format, 3, "boom");

        Assert.IsAssignableFrom<InvalidOperationException>(exception);
    }

    [Theory]
    [InlineData(PdfLoadError.Password, "密码")]
    [InlineData(PdfLoadError.Format, "损坏")]
    [InlineData(PdfLoadError.FileAccess, "无法访问")]
    [InlineData(PdfLoadError.Security, "安全")]
    [InlineData(PdfLoadError.Page, "页面")]
    [InlineData(PdfLoadError.Unknown, "请确认")]
    public void ToUserMessage_LoadException_MapsByCategory(PdfLoadError error, string expectedFragment)
    {
        string message = PdfOpenErrorMessageMapper.ToUserMessage(
            new PdfDocumentLoadException(error, 0, "technical detail"));

        Assert.Contains(expectedFragment, message);
        // Never leak the raw technical message to the user.
        Assert.DoesNotContain("technical detail", message);
    }

    [Fact]
    public void ToUserMessage_FileNotFound_IsFriendly()
    {
        string message = PdfOpenErrorMessageMapper.ToUserMessage(new FileNotFoundException());
        Assert.Contains("找不到", message);
    }

    [Fact]
    public void ToUserMessage_UnauthorizedAccess_MentionsPermission()
    {
        string message = PdfOpenErrorMessageMapper.ToUserMessage(new UnauthorizedAccessException());
        Assert.Contains("权限", message);
    }

    [Fact]
    public void ToUserMessage_IOException_MentionsInUse()
    {
        string message = PdfOpenErrorMessageMapper.ToUserMessage(new IOException("locked"));
        Assert.Contains("占用", message);
        Assert.DoesNotContain("locked", message);
    }

    [Fact]
    public void ToUserMessage_GenericException_FallsBack()
    {
        string message = PdfOpenErrorMessageMapper.ToUserMessage(new Exception("raw"));
        Assert.Contains("无法打开此文档", message);
        Assert.DoesNotContain("raw", message);
    }
}
