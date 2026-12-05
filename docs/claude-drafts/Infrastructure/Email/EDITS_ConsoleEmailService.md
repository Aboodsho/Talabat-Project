# ConsoleEmailService: implement the two new interface methods

```csharp
public Task SendPasswordChangedAsync(string toEmail, string fullName, CancellationToken cancellationToken = default)
{
    logger.LogInformation("[EMAIL:CONSOLE] Password changed alert -> {Email}", toEmail);
    return Task.CompletedTask;
}

public Task SendOrderStatusAsync(string toEmail, string fullName, Guid orderId, string status,
    string? trackingNumber, string? carrier, CancellationToken cancellationToken = default)
{
    logger.LogInformation("[EMAIL:CONSOLE] Order {OrderId} is {Status} (carrier={Carrier}, tracking={Tracking}) -> {Email}",
        orderId, status, carrier, trackingNumber, toEmail);
    return Task.CompletedTask;
}
```
(use the logger field/parameter name you already have in that class)
