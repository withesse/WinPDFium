using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace WinPDFium.Tests;

public sealed class RenderCoordinatorTests
{
    [Fact]
    public async Task RunLatestAsync_KeepsSupersededTokenUsableUntilRunCompletes()
    {
        using var coordinator = new RenderCoordinator();
        var firstStarted = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowFirstToFinish = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var registrationSucceeded = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);

        Task firstRun = coordinator.RunLatestAsync(
            new[] { 0 },
            async (_, cancellationToken) =>
            {
                firstStarted.SetResult(cancellationToken);
                await allowFirstToFinish.Task;

                using CancellationTokenRegistration registration = cancellationToken.Register(static () => { });
                registrationSucceeded.SetResult(null);
            });

        CancellationToken supersededToken = await firstStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Task secondRun = coordinator.RunLatestAsync(
            new[] { 1 },
            (_, _) => Task.CompletedTask);

        await secondRun.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(supersededToken.IsCancellationRequested);

        allowFirstToFinish.SetResult(null);
        await firstRun.WaitAsync(TimeSpan.FromSeconds(5));
        await registrationSucceeded.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }
}
