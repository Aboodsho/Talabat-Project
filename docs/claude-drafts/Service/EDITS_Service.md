# Service layer: edits to existing files

## 1) `IEmailService` -> add two methods

```csharp
Task SendPasswordChangedAsync(string toEmail, string fullName, CancellationToken cancellationToken = default);

Task SendOrderStatusAsync(
    string toEmail, string fullName, Guid orderId, string status,
    string? trackingNumber, string? carrier, CancellationToken cancellationToken = default);
```

## 2) `OrderDto` (Service/DTOs/Orders) -> replace the record, add the history DTO

```csharp
public sealed record OrderStatusHistoryDto(string Status, DateTime ChangedAt);

public sealed record OrderDto(
    Guid Id,
    string Status,
    DateTime CreatedAt,
    ShippingAddressDto ShippingAddress,
    IReadOnlyList<OrderItemDto> Items,
    decimal TotalAmount,
    string? TrackingNumber,                                  // NEW
    string? Carrier,                                         // NEW
    IReadOnlyList<OrderStatusHistoryDto> History);           // NEW
```

## 3) `OrderMapping.ToDto` -> replace the final `return`

```csharp
var history = order.StatusHistory
    .OrderBy(h => h.ChangedAtUtc)
    .Select(h => new OrderStatusHistoryDto(h.Status.ToString(), DateTime.SpecifyKind(h.ChangedAtUtc, DateTimeKind.Utc)))
    .ToList();

return new OrderDto(
    order.Id,
    order.Status.ToString(),
    order.CreatedAt,
    new ShippingAddressDto(a.Street, a.City, a.State, a.PostalCode, a.Country),
    items,
    order.TotalAmount,
    order.TrackingNumber,
    order.Carrier,
    history);
```
(`SpecifyKind(..., Utc)` makes the JSON end with "Z", so the browser shows the right local time.)

## 4) `UpdateOrderStatusCommand` + validator + handler

```csharp
public sealed record UpdateOrderStatusCommand(
    Guid OrderId,
    OrderAction Action,
    string? TrackingNumber = null,          // used only by Ship
    string? Carrier = null) : IRequest<Result>;

public sealed class UpdateOrderStatusCommandValidator : AbstractValidator<UpdateOrderStatusCommand>
{
    public UpdateOrderStatusCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.Action).IsInEnum();
        RuleFor(x => x.TrackingNumber).MaximumLength(Order.MaxTrackingNumberLength);
        RuleFor(x => x.Carrier).MaximumLength(Order.MaxCarrierLength);
    }
}

public sealed class UpdateOrderStatusCommandHandler(IUnitOfWork uow, IOrderNotifier notifier)
    : IRequestHandler<UpdateOrderStatusCommand, Result>
{
    public async Task<Result> Handle(UpdateOrderStatusCommand request, CancellationToken ct)
    {
        var order = await uow.Orders.GetByIdWithDetailsAsync(request.OrderId, ct);
        if (order is null)
            return Result.Failure("Order not found.");

        switch (request.Action)
        {
            case OrderAction.Confirm: order.Confirm(); break;
            case OrderAction.Ship:    order.Ship(request.TrackingNumber, request.Carrier); break;
            case OrderAction.Deliver: order.Deliver(); break;
        }

        await uow.SaveChangesAsync(ct);

        notifier.NotifyStatusChanged(order);     // AFTER a successful save, so we never announce something that did not happen
        return Result.Success();
    }
}
```

## 5) `AdminCancelOrderCommandHandler` -> inject the notifier

```csharp
public sealed class AdminCancelOrderCommandHandler(IUnitOfWork uow, IOrderNotifier notifier)
    : IRequestHandler<AdminCancelOrderCommand, Result>
{
    public async Task<Result> Handle(AdminCancelOrderCommand request, CancellationToken ct)
    {
        var order = await uow.Orders.GetByIdWithDetailsAsync(request.OrderId, ct);
        if (order is null)
            return Result.Failure("Order not found.");

        order.Cancel();
        await OrderStockRestorer.RestoreAsync(uow, order, ct);
        await uow.SaveChangesAsync(ct);

        notifier.NotifyStatusChanged(order);
        return Result.Success();
    }
}
```

`CancelMyOrder` (the customer cancelling his own order) does NOT notify: he just did it.
