using CleanArchitecture.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace CleanArchitecture.Infrastructure.Shared.Services;

/// <summary>
/// Implementasi fallback no-op untuk <see cref="IEventBus"/> ketika distributed messaging
/// (MassTransit) dinonaktifkan atau tidak disertakan dalam proyek.
/// </summary>
public sealed class NullEventBus : IEventBus
{
    private readonly ILogger<NullEventBus> _logger;

    public NullEventBus(ILogger<NullEventBus> logger)
    {
        _logger = logger;
    }

    public Task PublishAsync<T>(T message, CancellationToken cancellationToken = default)
        where T : class
    {
        _logger.LogDebug(
            "NullEventBus skipped publishing event {EventType} because distributed messaging is not active.",
            typeof(T).Name);
        return Task.CompletedTask;
    }
}
