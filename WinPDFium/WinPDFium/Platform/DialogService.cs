using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinPDFium.Core;

namespace WinPDFium.Platform;

internal sealed class DialogService
{
    public async Task ShowDocumentPropertiesAsync(
        XamlRoot? xamlRoot,
        PdfDocumentInfo info,
        string? filePath,
        long? fileSizeBytes)
    {
        var rows = new List<(string Label, string Value)>
        {
            ("文件", FormatFileName(filePath)),
            ("标题", info.Title),
            ("作者", info.Author),
            ("主题", info.Subject),
            ("关键字", info.Keywords),
            ("应用程序", info.Creator),
            ("PDF 生成程序", info.Producer),
            ("创建时间", FormatPdfDate(info.CreationDate)),
            ("修改时间", FormatPdfDate(info.ModifiedDate)),
            ("PDF 版本", info.PdfVersion),
            ("页数", info.PageCount.ToString()),
            ("文件大小", FormatFileSize(fileSizeBytes)),
            ("权限", FormatPermissions(info)),
        };

        var grid = new Grid { RowSpacing = 6, ColumnSpacing = 16 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        int row = 0;
        foreach ((string label, string value) in rows)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var labelBlock = new TextBlock
            {
                Text = label,
                FontWeight = FontWeights.SemiBold,
            };
            Grid.SetRow(labelBlock, row);
            Grid.SetColumn(labelBlock, 0);
            grid.Children.Add(labelBlock);

            var valueBlock = new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(value) ? "—" : value,
                TextWrapping = TextWrapping.Wrap,
                IsTextSelectionEnabled = true,
            };
            Grid.SetRow(valueBlock, row);
            Grid.SetColumn(valueBlock, 1);
            grid.Children.Add(valueBlock);
            row++;
        }

        var dialog = new ContentDialog
        {
            Title = "文档属性",
            Content = new ScrollViewer { Content = grid, MaxHeight = 480, MinWidth = 360 },
            CloseButtonText = "关闭",
            XamlRoot = xamlRoot,
        };

        await dialog.ShowAsync();
    }

    private static string FormatFileName(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return string.Empty;
        }

        try
        {
            return System.IO.Path.GetFileName(filePath);
        }
        catch
        {
            return filePath;
        }
    }

    private static string FormatFileSize(long? bytes)
    {
        if (bytes is not long size || size < 0)
        {
            return string.Empty;
        }

        string[] units = { "B", "KB", "MB", "GB" };
        double value = size;
        int unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return unit == 0 ? $"{size} B" : $"{value:0.0} {units[unit]} ({size:N0} B)";
    }

    private static string FormatPermissions(PdfDocumentInfo info)
    {
        string printing = info.AllowsPrinting ? "允许打印" : "禁止打印";
        string copying = info.AllowsCopying ? "允许复制" : "禁止复制";
        return $"{printing} · {copying}";
    }

    private static string FormatPdfDate(string raw)
    {
        // PDF dates look like D:YYYYMMDDHHmmSS±HH'mm'. Show a friendly form when parseable.
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        string s = raw.StartsWith("D:", StringComparison.Ordinal) ? raw[2..] : raw;
        if (s.Length >= 8 &&
            int.TryParse(s.AsSpan(0, 4), out int year) &&
            int.TryParse(s.AsSpan(4, 2), out int month) &&
            int.TryParse(s.AsSpan(6, 2), out int day))
        {
            int hour = s.Length >= 10 && int.TryParse(s.AsSpan(8, 2), out int h) ? h : 0;
            int minute = s.Length >= 12 && int.TryParse(s.AsSpan(10, 2), out int m) ? m : 0;
            try
            {
                return new DateTime(year, month, day, hour, minute, 0).ToString("yyyy-MM-dd HH:mm");
            }
            catch
            {
                return raw;
            }
        }

        return raw;
    }

    /// <summary>
    /// A link target embedded in a PDF is untrusted content, so never open it silently: show the
    /// full URL and require explicit confirmation. Only http/https/mailto are offered. Returns true
    /// when the tap was consumed (a recognized link was presented), regardless of the user's choice.
    /// </summary>
    public async Task<bool> ConfirmAndOpenUriAsync(XamlRoot? xamlRoot, string uri)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out Uri? parsed) ||
            (parsed.Scheme != Uri.UriSchemeHttp &&
             parsed.Scheme != Uri.UriSchemeHttps &&
             parsed.Scheme != Uri.UriSchemeMailto))
        {
            return false;
        }

        var dialog = new ContentDialog
        {
            Title = "打开链接",
            Content = new TextBlock
            {
                Text = uri,
                TextWrapping = TextWrapping.Wrap,
                IsTextSelectionEnabled = true,
            },
            PrimaryButtonText = "打开",
            CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = xamlRoot,
        };

        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
        {
            await Windows.System.Launcher.LaunchUriAsync(parsed);
        }

        return true;
    }

    public async Task ShowErrorAsync(XamlRoot? xamlRoot, string title, string message)
    {
        var dialog = new ContentDialog
        {
            Title = title,
            Content = message,
            CloseButtonText = "确定",
            XamlRoot = xamlRoot
        };

        await dialog.ShowAsync();
    }

    public async Task<string?> ShowCommentInputAsync(XamlRoot? xamlRoot)
    {
        var input = new TextBox
        {
            AcceptsReturn = true,
            Height = 92,
            MinWidth = 280,
            PlaceholderText = "输入批注内容",
            TextWrapping = TextWrapping.Wrap
        };

        var dialog = new ContentDialog
        {
            Title = "添加批注",
            Content = input,
            PrimaryButtonText = "添加",
            CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = xamlRoot
        };

        ContentDialogResult result = await dialog.ShowAsync();
        return result == ContentDialogResult.Primary
            ? input.Text
            : null;
    }
}
