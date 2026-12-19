using MediatR;

namespace Service.Features.Orders.Events;

public sealed record OrderStatusChangedEvent(
    Guid OrderId,
    Guid CustomerId,
    string Status,
    string? TrackingNumber,
    string? Carrier) : INotification;
