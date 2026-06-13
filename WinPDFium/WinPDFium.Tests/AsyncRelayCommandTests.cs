using System;
using System.Threading.Tasks;
using Xunit;

namespace WinPDFium.Tests;

public sealed class AsyncRelayCommandTests
{
    [Fact]
    public async Task ExecuteAsync_RunsTaskWhenEnabled()
    {
        int count = 0;
        var command = new AsyncRelayCommand(() =>
        {
            count++;
            return Task.CompletedTask;
        });

        await command.ExecuteAsync();

        Assert.Equal(1, count);
        Assert.False(command.IsRunning);
        Assert.True(command.CanExecute(null));
    }

    [Fact]
    public async Task ExecuteAsync_DoesNotRunTaskWhenDisabled()
    {
        int count = 0;
        var command = new AsyncRelayCommand(() =>
        {
            count++;
            return Task.CompletedTask;
        }, () => false);

        await command.ExecuteAsync();

        Assert.Equal(0, count);
        Assert.False(command.CanExecute(null));
    }

    [Fact]
    public async Task ExecuteAsync_DisablesCommandWhileRunning()
    {
        var completion = new TaskCompletionSource();
        var command = new AsyncRelayCommand(() => completion.Task);
        int eventCount = 0;
        command.CanExecuteChanged += (_, _) => eventCount++;

        Task runTask = command.ExecuteAsync();

        Assert.True(command.IsRunning);
        Assert.False(command.CanExecute(null));

        completion.SetResult();
        await runTask;

        Assert.False(command.IsRunning);
        Assert.True(command.CanExecute(null));
        Assert.Equal(2, eventCount);
    }

    [Fact]
    public async Task ExecuteAsync_RestoresCanExecuteAfterException()
    {
        var command = new AsyncRelayCommand(() => throw new InvalidOperationException("failed"));

        await Assert.ThrowsAsync<InvalidOperationException>(command.ExecuteAsync);

        Assert.False(command.IsRunning);
        Assert.True(command.CanExecute(null));
    }
}
