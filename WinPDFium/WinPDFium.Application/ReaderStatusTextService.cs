using System;

namespace WinPDFium;

public sealed class ReaderStatusTextService
{
    public string NewTabCreated()
    {
        return "已新建标签页";
    }

    public string CommentAnnotationAdded()
    {
        return "批注已添加";
    }

    public string DefaultAnnotationAdded(string? activeTool)
    {
        return $"{activeTool}已添加";
    }

    public string DocumentStateRestoreFailed()
    {
        return "阅读状态恢复失败";
    }

    public string AnnotationRestoreFailed()
    {
        return "批注恢复失败";
    }

    public string DocumentStateSaved()
    {
        return "阅读状态已保存";
    }

    public string DocumentStateSaveFailed()
    {
        return "阅读状态保存失败";
    }

    public string BookmarksCleared()
    {
        return "书签已清空";
    }

    public string TextSelectionCleared()
    {
        return "文本选择已清除";
    }

    public string TextSelectionStarted()
    {
        return "正在选择文本...";
    }

    public string NoTextSelected()
    {
        return "未选择文本";
    }

    public string TextSelected(string text, int maxLength = 80)
    {
        return $"已选择文本：{NormalizePreviewText(text, maxLength)}";
    }

    public string SelectedTextCopied()
    {
        return "已复制所选文本";
    }

    public string CurrentPageHasNoCopyableText(int pageIndex)
    {
        return $"第 {pageIndex + 1} 页没有可复制文本";
    }

    public string CurrentPageTextCopied(int pageIndex)
    {
        return $"已复制第 {pageIndex + 1} 页文本";
    }

    public string AnnotationGestureCompleted(string? activeTool)
    {
        return activeTool == ReaderToolNames.Ink ? "手写轨迹已添加" : "高亮已添加";
    }

    public string AnnotationUndone(int pageIndex)
    {
        return $"已撤销第 {pageIndex + 1} 页上一处标注";
    }

    public string CurrentPageAnnotationsCleared(int pageIndex, int count)
    {
        return $"已清除第 {pageIndex + 1} 页 {count} 处标注";
    }

    public string AllAnnotationsCleared(int count)
    {
        return $"已清除全部 {count} 处标注";
    }

    private static string NormalizePreviewText(string text, int maxLength)
    {
        string title = string.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (title.Length == 0)
        {
            return "选中文本";
        }

        return title.Length <= maxLength
            ? title
            : $"{title[..Math.Max(1, maxLength - 3)]}...";
    }
}
