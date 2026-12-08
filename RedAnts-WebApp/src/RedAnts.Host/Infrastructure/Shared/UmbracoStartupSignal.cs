using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace RedAnts.Infrastructure.Shared;

public sealed class UmbracoStartupSignal : INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    private static readonly TaskCompletionSource Signal = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public static Task Started => Signal.Task;

    public Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken cancellationToken)
    {
        Signal.TrySetResult();
        return Task.CompletedTask;
    }
}
