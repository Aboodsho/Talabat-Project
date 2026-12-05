using Domain.Entities;

namespace Service.Interfaces
{
    /// Tells the customer about an order status change (email always, SMS/WhatsApp if he opted in).
    /// Fire-and-forget: it only QUEUES the work, so a slow or failing provider never affects the admin's request.
    public interface IOrderNotifier
    {
        void NotifyStatusChanged(Order order);
    }
}
