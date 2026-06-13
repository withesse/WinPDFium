using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WinPDFium.Platform;

internal sealed class DialogService
{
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
