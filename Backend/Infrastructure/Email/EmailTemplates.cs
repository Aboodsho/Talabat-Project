using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Email
{
    internal sealed record EmailContent(string Subject, string Html, string Text);

    internal static class EmailTemplates
    {
        public static EmailContent ConfirmEmail(string fullName, string link) => Build(
            subject: "Confirm your email",
            heading: "Welcome!",
            intro: "Please confirm your email address to activate your account.",
            buttonText: "Confirm email",
            footer: "This link expires in 24 hours. If you did not create an account, ignore this email.",
            fullName, link);

        public static EmailContent ResetPassword(string fullName, string link) => Build(
            subject: "Reset your password",
            heading: "Password reset",
            intro: "We received a request to reset your password.",
            buttonText: "Reset password",
            footer: "This link expires in 24 hours. If you did not request this, ignore this email and your password stays the same.",
            fullName, link);

        // Security alert only: no button, no link
        public static EmailContent PasswordChanged(string fullName) => Build(
            subject: "Your password was changed",
            heading: "Password changed",
            intro: "The password of your account was just changed.",
            buttonText: null,
            footer: "If this was not you, reset your password immediately using 'Forgot password'.",
            fullName, link: null);

        public static EmailContent OrderPlaced(
            string fullName, Guid orderId, string status, string? trackingNumber, string? carrier)
            => OrderUpdate("Your order was placed", "Order received",
                "We have received your order.", fullName, orderId, status, trackingNumber, carrier);

        public static EmailContent OrderStatus(
            string fullName, Guid orderId, string status, string? trackingNumber, string? carrier)
            => OrderUpdate("Your order status changed", "Order update",
                "There is an update to your order.", fullName, orderId, status, trackingNumber, carrier);

        public static EmailContent AdminNewOrder(string customerName, Guid orderId, Guid customerId, string status)
        {
            var html = $"""
                <div style="font-family:Arial,sans-serif;max-width:480px;margin:auto;padding:24px;color:#222">
                  <h2>New order</h2>
                  <p>Order: {WebHtml(orderId.ToString())}</p>
                  <p>Customer: {WebHtml(customerName)}</p>
                  <p>Customer ID: {WebHtml(customerId.ToString())}</p>
                  <p>Status: {WebHtml(status)}</p>
                </div>
                """;
            var text = $"New order {orderId}. Customer: {customerName} ({customerId}). Status: {status}.";
            return new EmailContent("New order placed", html, text);
        }

        private static EmailContent OrderUpdate(
            string subject, string heading, string intro, string fullName,
            Guid orderId, string status, string? trackingNumber, string? carrier)
        {
            var tracking = string.IsNullOrWhiteSpace(trackingNumber) ? "Not provided" : trackingNumber;
            var carrierName = string.IsNullOrWhiteSpace(carrier) ? "Not provided" : carrier;
            var html = $"""
                <div style="font-family:Arial,sans-serif;max-width:480px;margin:auto;padding:24px;color:#222">
                  <h2>{heading}</h2>
                  <p>Hi {WebHtml(fullName)},</p>
                  <p>{intro}</p>
                  <p>Order: {WebHtml(orderId.ToString())}</p>
                  <p>Status: {WebHtml(status)}</p>
                  <p>Carrier: {WebHtml(carrierName)}</p>
                  <p>Tracking: {WebHtml(tracking)}</p>
                </div>
                """;
            var text = $"Hi {fullName},\n\n{intro}\nOrder: {orderId}\nStatus: {status}\nCarrier: {carrierName}\nTracking: {tracking}";
            return new EmailContent(subject, html, text);
        }

        private static EmailContent Build(
            string subject, string heading, string intro, string? buttonText, string footer,
            string fullName, string? link)
        {
            // fullName is user input: always HTML-encode it before putting it in HTML
            var name = WebHtml(fullName);
            var hasLink = !string.IsNullOrEmpty(link) && !string.IsNullOrEmpty(buttonText);

            var action = hasLink
                ? $"""
              <p style="margin:24px 0">
                <a href="{WebHtml(link!)}" style="background:#2563eb;color:#fff;padding:12px 20px;border-radius:6px;text-decoration:none;display:inline-block">{buttonText}</a>
              </p>
              <p style="font-size:13px;color:#555">If the button does not work, copy this link into your browser:<br>{WebHtml(link!)}</p>
              """
                : string.Empty;

            var html = $"""
            <div style="font-family:Arial,sans-serif;max-width:480px;margin:auto;padding:24px;color:#222">
              <h2 style="margin:0 0 16px">{heading}</h2>
              <p>Hi {name},</p>
              <p>{intro}</p>
              {action}
              <p style="font-size:12px;color:#888">{footer}</p>
            </div>
            """;

            var text = hasLink
                ? $"Hi {fullName},\n\n{intro}\n\n{link}\n\n{footer}"
                : $"Hi {fullName},\n\n{intro}\n\n{footer}";

            return new EmailContent(subject, html, text);
        }

        private static string WebHtml(string value) => WebUtility.HtmlEncode(value);
    }
}
