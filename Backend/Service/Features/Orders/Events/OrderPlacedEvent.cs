using MediatR;

namespace Service.Features.Orders.Events;

public sealed record OrderPlacedEvent(
    Guid OrderId,
    Guid CustomerId,
    string Status,
    string? TrackingNumber,
    string? Carrier) : INotification;
