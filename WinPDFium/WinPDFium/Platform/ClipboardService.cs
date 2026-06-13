using Windows.ApplicationModel.DataTransfer;

namespace WinPDFium.Platform;

internal sealed class ClipboardService
{
    public void SetText(string text)
    {
        var package = new DataPackage();
        package.SetText(text);
        Clipboard.SetContent(package);
        Clipboard.Flush();
    }
}
