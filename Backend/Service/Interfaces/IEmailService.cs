using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Service.Interfaces
{
    public interface IEmailService
    {
        Task SendEmailConfirmationAsync(
            string toEmail, string fullName, Guid userId, string token,
            CancellationToken cancellationToken = default);

        Task SendPasswordResetAsync(
            string toEmail, string fullName, Guid userId, string token,
            CancellationToken cancellationToken = default);

        Task SendPasswordChangedAsync(
            string toEmail, string fullName,
            CancellationToken cancellationToken = default);

        Task SendOrderPlacedAsync(
            string toEmail, string fullName, Guid orderId, string status,
            string? trackingNumber, string? carrier,
            CancellationToken cancellationToken = default);

        Task SendOrderStatusAsync(
            string toEmail, string fullName, Guid orderId, string status,
            string? trackingNumber, string? carrier,
            CancellationToken cancellationToken = default);

        Task SendAdminNewOrderAsync(
            string toEmail, string customerName, Guid orderId, Guid customerId, string status,
            CancellationToken cancellationToken = default);
    }
}
