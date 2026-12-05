namespace API.Contracts.Orders
{
    public sealed record ShipOrderRequest(string? TrackingNumber, string? Carrier);
}
