using Domain.Entities;
using Domain.Enums;
using Domain.Tests.Helpers;
using Xunit;

namespace Domain.Tests;

public class OrderTrackingTests
{
    private static Order CreateOrder()
        => new(Guid.NewGuid(), new[] { (Guid.NewGuid(), 2, 50m) }, "1 Main St", "Cairo", null, null, "Egypt");

    [Fact]
    public void NewOrder_StartsWithPendingHistoryEntry()
    {
        var order = CreateOrder();

        var entry = Assert.Single(order.StatusHistory);
        Assert.Equal(OrderStatus.Pending, entry.Status);
    }

    [Fact]
    public void FullLifecycle_RecordsEveryStatusInOrder()
    {
        var order = CreateOrder();

        order.Confirm();
        order.Ship("TRK-1", "DHL");
        order.Deliver();

        var statuses = order.StatusHistory.Select(h => h.Status).ToList();
        Assert.Equal(
            new[] { OrderStatus.Pending, OrderStatus.Confirmed, OrderStatus.Shipped, OrderStatus.Delivered },
            statuses);
    }

    [Fact]
    public void Ship_StoresTrackingNumberAndCarrier_Trimmed()
    {
        var order = CreateOrder();
        order.Confirm();

        order.Ship("  TRK-123  ", "  DHL ");

        Assert.Equal("TRK-123", order.TrackingNumber);
        Assert.Equal("DHL", order.Carrier);
    }

    [Fact]
    public void Ship_WithoutTracking_IsAllowed()
    {
        var order = CreateOrder();
        order.Confirm();

        order.Ship();

        Assert.Null(order.TrackingNumber);
        Assert.Null(order.Carrier);
        Assert.Equal(OrderStatus.Shipped, order.Status);
    }

    [Fact]
    public void Ship_TooLongTrackingNumber_Throws_AndDoesNotChangeState()
    {
        var order = CreateOrder();
        order.Confirm();

        DomainAssert.Throws("order.invalid_tracking", () => order.Ship(new string('x', 51)));

        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.Equal(2, order.StatusHistory.Count);   // Pending + Confirmed only
    }

    [Fact]
    public void InvalidTransition_DoesNotAddHistory()
    {
        var order = CreateOrder();

        DomainAssert.Throws("order.invalid_transition", () => order.Ship());

        Assert.Single(order.StatusHistory);
    }

    [Fact]
    public void Cancel_IsRecorded()
    {
        var order = CreateOrder();

        order.Cancel();

        Assert.Equal(OrderStatus.Cancelled, order.StatusHistory.Last().Status);
    }
}
