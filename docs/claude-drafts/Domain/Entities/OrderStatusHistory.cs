using Domain.Enums;

namespace Domain.Entities
{
    /// One row per status change. Created ONLY by Order (internal ctor), so a change can never go unrecorded.
    public class OrderStatusHistory : BaseEntity
    {
        public Guid OrderId { get; private set; }
        public OrderStatus Status { get; private set; }
        public DateTime ChangedAtUtc { get; private set; }
        public string? Note { get; private set; }

        private OrderStatusHistory() { } // EF Core

        internal OrderStatusHistory(Guid orderId, OrderStatus status, string? note = null)
        {
            OrderId = orderId;
            Status = status;
            Note = note;
            ChangedAtUtc = DateTime.UtcNow;
        }
    }
}
