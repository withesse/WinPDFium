namespace WinPDFium;

public sealed class PrintStatusService
{
    public string GetCompletionStatus(PrintCompletionKind completion)
    {
        return completion switch
        {
            PrintCompletionKind.Submitted => "打印任务已提交",
            PrintCompletionKind.Canceled => "打印已取消",
            PrintCompletionKind.Failed => "打印失败",
            _ => "打印流程已结束"
        };
    }

    public string GetPreviewRenderFailedStatus(string message)
    {
        return $"打印预览渲染失败：{message}";
    }

    public string GetPageGenerationFailedStatus(string message)
    {
        return $"打印页面生成失败：{message}";
    }
}

public enum PrintCompletionKind
{
    Unknown,
    Submitted,
    Canceled,
    Failed
}
