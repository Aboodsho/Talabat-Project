using Domain.Enums;

namespace Domain.Entities
{
    public class OrderStatusHistory : BaseEntity
    {
        public Guid OrderId { get; private set; }
        public OrderStatus Status { get; private set; }
        public DateTime ChangedAtUtc { get; private set; }
        public string? Note { get; private set; }

        private OrderStatusHistory() { }

        internal OrderStatusHistory(Guid orderId, OrderStatus status, string? note)
        {
            OrderId = orderId;
            Status = status;
            ChangedAtUtc = DateTime.UtcNow;
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        }
    }
}
