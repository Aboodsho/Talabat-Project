# AdminOrdersController: the `ship` endpoint now accepts an optional body

Add this request class (same file or `API/Contracts`):

```csharp
public sealed record ShipOrderRequest(string? TrackingNumber, string? Carrier);
```

Replace the existing `ship` action:

```csharp
[HttpPost("{id:guid}/ship")]
public async Task<IActionResult> Ship(Guid id, [FromBody] ShipOrderRequest? body, CancellationToken ct)
{
    var result = await _mediator.Send(
        new UpdateOrderStatusCommand(id, OrderAction.Ship, body?.TrackingNumber, body?.Carrier), ct);

    return result.IsSuccess ? NoContent() : NotFound(result.Error);
}
```

`confirm` and `deliver` stay as they are. An empty body still works (tracking is optional).
