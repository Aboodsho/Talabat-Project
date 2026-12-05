using System.Net;

namespace Infrastructure.Email;

internal sealed record EmailContent(string Subject, string Html, string Text);

internal static class EmailTemplates
{
    public static EmailContent ConfirmEmail(string fullName, string link) => Build(
        subject: "Confirm your email",
        heading: "Welcome!",
        intro: "Please confirm your email address to activate your account.",
        footer: "This link expires in 24 hours. If you did not create an account, ignore this email.",
        fullName, link, "Confirm email");

    public static EmailContent ResetPassword(string fullName, string link) => Build(
        subject: "Reset your password",
        heading: "Password reset",
        intro: "We received a request to reset your password.",
        footer: "This link expires in 24 hours. If you did not request this, ignore this email and your password stays the same.",
        fullName, link, "Reset password");

    // NEW: no button, it is only a security alert
    public static EmailContent PasswordChanged(string fullName) => Build(
        subject: "Your password was changed",
        heading: "Password changed",
        intro: "The password of your account was just changed.",
        footer: "If this was not you, reset your password immediately using 'Forgot password' and contact support.",
        fullName, link: null, buttonText: null);

    // NEW
    public static EmailContent OrderStatus(string fullName, Guid orderId, string status, string? trackingNumber, string? carrier, string link)
    {
        var shortId = orderId.ToString("N")[..8];
        var lines = OrderStatusSentence(shortId, status);
        if (!string.IsNullOrWhiteSpace(carrier)) lines += $" Carrier: {carrier}.";
        if (!string.IsNullOrWhiteSpace(trackingNumber)) lines += $" Tracking number: {trackingNumber}.";

        return Build(
            subject: $"Order #{shortId}: {status}",
            heading: $"Order {status.ToLowerInvariant()}",
            intro: lines,
            footer: "You can follow your order any time from your account.",
            fullName, link, "View order");
    }

    public static string OrderStatusSentence(string shortId, string status) => status switch
    {
        "Pending" => $"We received your order #{shortId}.",
        "Confirmed" => $"Your order #{shortId} was confirmed.",
        "Shipped" => $"Your order #{shortId} was shipped.",
        "Delivered" => $"Your order #{shortId} was delivered.",
        "Cancelled" => $"Your order #{shortId} was cancelled.",
        _ => $"Your order #{shortId} is now {status}."
    };

    private static EmailContent Build(
        string subject, string heading, string intro, string footer,
        string fullName, string? link, string? buttonText)
    {
        // fullName / carrier / tracking are user or admin input: always HTML-encode before putting them in HTML
        var name = WebUtility.HtmlEncode(fullName);
        var safeIntro = WebUtility.HtmlEncode(intro);
        var href = link is null ? null : WebUtility.HtmlEncode(link);

        var button = href is null ? string.Empty : $"""
              <p style="margin:24px 0">
                <a href="{href}" style="background:#2563eb;color:#fff;padding:12px 20px;border-radius:6px;text-decoration:none;display:inline-block">{buttonText}</a>
              </p>
              <p style="font-size:13px;color:#555">If the button does not work, copy this link into your browser:<br>{href}</p>
            """;

        var html = $"""
            <div style="font-family:Arial,sans-serif;max-width:480px;margin:auto;padding:24px;color:#222">
              <h2 style="margin:0 0 16px">{WebUtility.HtmlEncode(heading)}</h2>
              <p>Hi {name},</p>
              <p>{safeIntro}</p>
            {button}
              <p style="font-size:12px;color:#888">{WebUtility.HtmlEncode(footer)}</p>
            </div>
            """;

        var text = $"Hi {fullName},\n\n{intro}\n\n{(link is null ? "" : link + "\n\n")}{footer}";

        return new EmailContent(subject, html, text);
    }
}
