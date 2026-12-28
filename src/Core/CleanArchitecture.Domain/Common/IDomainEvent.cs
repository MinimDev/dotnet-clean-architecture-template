namespace CleanArchitecture.Domain.Common;

/// <summary>
/// Marker interface murni untuk domain events (bebas ketergantungan paket eksternal).
/// </summary>
public interface IDomainEvent
{
    DateTime OccurredOn { get; }
}
