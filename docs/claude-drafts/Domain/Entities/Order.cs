using Domain.Enums;
using Domain.Exceptions;

namespace Domain.Entities
{
    // CHANGES vs your current file (search "NEW"):
    //  - TrackingNumber, Carrier, StatusHistory
    //  - every state change calls Record(...)
    //  - Ship(trackingNumber, carrier): both optional, so existing calls to Ship() still compile
    public class Order : BaseEntity
    {
        public const int MaxTrackingNumberLength = 50;   // NEW
        public const int MaxCarrierLength = 100;         // NEW

        public Guid CustomerId { get; private set; }
        public OrderStatus Status { get; private set; }
        public OrderShippingAddress ShippingAddress { get; private set; } = default!;
        public decimal TotalAmount => _Items.Sum(i => i.Quantity * i.UnitPrice);

        public string? TrackingNumber { get; private set; }   // NEW
        public string? Carrier { get; private set; }          // NEW

        private readonly List<OrderItem> _Items = new();
        public IReadOnlyCollection<OrderItem> Items => _Items.AsReadOnly();

        private readonly List<OrderStatusHistory> _statusHistory = new();   // NEW
        public IReadOnlyCollection<OrderStatusHistory> StatusHistory => _statusHistory.AsReadOnly();   // NEW

        private Order() { }

        public Order(
            Guid customerId,
            IEnumerable<(Guid ProductId, int Quantity, decimal UnitPrice)> items,
            string street, string city, string? state, string? postalCode, string country)
        {
            if (customerId == Guid.Empty)
                throw new DomainException("order.invalid_customer", "CustomerId is required.");

            var itemList = items?.ToList();
            if (itemList is null || itemList.Count == 0)
                throw new DomainException("order.empty_items", "Order must contain at least one item.");

            CustomerId = customerId;
            Status = OrderStatus.Pending;

            foreach (var item in itemList)
                _Items.Add(new OrderItem(Id, item.ProductId, item.Quantity, item.UnitPrice));

            ShippingAddress = new OrderShippingAddress(Id, street, city, state, postalCode, country);

            Record(OrderStatus.Pending);   // NEW
        }

        public void Confirm()
        {
            if (Status != OrderStatus.Pending)
                throw new DomainException("order.invalid_transition", $"Cannot confirm an order in '{Status}' status.");

            Status = OrderStatus.Confirmed;
            Record(Status);   // NEW
            MarkAsUpdated();
        }

        public void Ship(string? trackingNumber = null, string? carrier = null)   // NEW: optional params
        {
            if (Status != OrderStatus.Confirmed)
                throw new DomainException("order.invalid_transition", $"Cannot ship an order in '{Status}' status.");

            var tracking = Normalize(trackingNumber);
            var carrierName = Normalize(carrier);

            if (tracking is { Length: > MaxTrackingNumberLength })
                throw new DomainException("order.invalid_tracking", $"Tracking number cannot exceed {MaxTrackingNumberLength} characters.");
            if (carrierName is { Length: > MaxCarrierLength })
                throw new DomainException("order.invalid_tracking", $"Carrier name cannot exceed {MaxCarrierLength} characters.");

            TrackingNumber = tracking;
            Carrier = carrierName;
            Status = OrderStatus.Shipped;
            Record(Status);   // NEW
            MarkAsUpdated();
        }

        public void Deliver()
        {
            if (Status != OrderStatus.Shipped)
                throw new DomainException("order.invalid_transition", $"Cannot deliver an order in '{Status}' status.");

            Status = OrderStatus.Delivered;
            Record(Status);   // NEW
            MarkAsUpdated();
        }

        public void Cancel()
        {
            if (Status is OrderStatus.Shipped or OrderStatus.Delivered or OrderStatus.Cancelled)
                throw new DomainException("order.invalid_transition", $"Cannot cancel an order in '{Status}' status.");

            Status = OrderStatus.Cancelled;
            Record(Status);   // NEW
            MarkAsUpdated();
        }

        public void UpdateShippingAddress(string street, string city, string? state, string? postalCode, string country)
        {
            if (Status is OrderStatus.Shipped or OrderStatus.Delivered or OrderStatus.Cancelled)
                throw new DomainException("order.invalid_transition",
                    $"Cannot update shipping address for an order in '{Status}' status.");

            ShippingAddress.Update(street, city, state, postalCode, country);
            MarkAsUpdated();
        }

        // NEW
        private void Record(OrderStatus status, string? note = null)
            => _statusHistory.Add(new OrderStatusHistory(Id, status, note));

        // NEW
        private static string? Normalize(string? value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
