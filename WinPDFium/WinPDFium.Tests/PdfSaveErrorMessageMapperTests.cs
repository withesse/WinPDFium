using System;
using System.IO;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PdfSaveErrorMessageMapperTests
{
    [Fact]
    public void ToUserMessage_IOException_MentionsInUse()
    {
        string message = PdfSaveErrorMessageMapper.ToUserMessage(new IOException("sharing violation"));

        Assert.Contains("占用", message);
        Assert.DoesNotContain("sharing violation", message);
    }

    [Fact]
    public void ToUserMessage_UnauthorizedAccess_MentionsPermission()
    {
        string message = PdfSaveErrorMessageMapper.ToUserMessage(new UnauthorizedAccessException());

        Assert.Contains("权限", message);
    }

    [Fact]
    public void ToUserMessage_DirectoryNotFound_MentionsLocation()
    {
        string message = PdfSaveErrorMessageMapper.ToUserMessage(new DirectoryNotFoundException());

        Assert.Contains("目标位置不存在", message);
    }

    [Fact]
    public void ToUserMessage_GenericException_FallsBack()
    {
        string message = PdfSaveErrorMessageMapper.ToUserMessage(new Exception("raw detail"));

        Assert.Contains("无法保存此文档", message);
        Assert.DoesNotContain("raw detail", message);
    }
}
