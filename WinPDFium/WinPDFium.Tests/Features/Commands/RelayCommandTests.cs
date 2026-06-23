using Xunit;

namespace WinPDFium.Tests;

public sealed class RelayCommandTests
{
    [Fact]
    public void Execute_RunsActionWhenEnabled()
    {
        int count = 0;
        var command = new RelayCommand(() => count++);

        command.Execute(null);

        Assert.Equal(1, count);
    }

    [Fact]
    public void Execute_DoesNotRunActionWhenDisabled()
    {
        int count = 0;
        var command = new RelayCommand(() => count++, () => false);

        command.Execute(null);

        Assert.Equal(0, count);
        Assert.False(command.CanExecute(null));
    }

    [Fact]
    public void NotifyCanExecuteChanged_RaisesEvent()
    {
        var command = new RelayCommand(() => { });
        int eventCount = 0;
        command.CanExecuteChanged += (_, _) => eventCount++;

        command.NotifyCanExecuteChanged();

        Assert.Equal(1, eventCount);
    }
}
