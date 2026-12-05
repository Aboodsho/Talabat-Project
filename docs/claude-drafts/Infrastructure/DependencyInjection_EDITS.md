# Infrastructure/DependencyInjection.cs

## 1) Replace the whole "email provider" block I gave you before with this

```csharp
// ---------- Background queue (one queue + one worker for the whole app) ----------
services.AddSingleton<BackgroundJobQueue>();
services.AddSingleton<IBackgroundJobQueue>(sp => sp.GetRequiredService<BackgroundJobQueue>());
services.AddHostedService<BackgroundJobWorker>();

// ---------- Email: the REAL sender is registered under a key, the app injects the QUEUED wrapper ----------
var emailProvider = configuration["Email:Provider"] ?? "Console";

if (emailProvider.Equals("Smtp", StringComparison.OrdinalIgnoreCase))
{
    services.AddOptions<SmtpSettings>()
        .Bind(configuration.GetSection(SmtpSettings.SectionName))
        .ValidateDataAnnotations()
        .ValidateOnStart();

    services.AddKeyedScoped<IEmailService, SmtpEmailService>(EmailKeys.Inner);
}
else if (emailProvider.Equals("Console", StringComparison.OrdinalIgnoreCase))
{
    services.AddKeyedScoped<IEmailService, ConsoleEmailService>(EmailKeys.Inner);
}
else
{
    throw new InvalidOperationException($"Unknown Email:Provider '{emailProvider}'. Use 'Console' or 'Smtp'.");
}

services.AddScoped<IEmailService, QueuedEmailService>();   // what handlers get

// ---------- SMS / WhatsApp ----------
var messagingProvider = configuration["Messaging:Provider"] ?? "Console";

if (messagingProvider.Equals("Twilio", StringComparison.OrdinalIgnoreCase))
{
    services.AddOptions<TwilioSettings>()
        .Bind(configuration.GetSection(TwilioSettings.SectionName))
        .ValidateDataAnnotations()
        .ValidateOnStart();

    services.AddHttpClient<IMessageSender, TwilioMessageSender>(c =>
    {
        c.BaseAddress = new Uri("https://api.twilio.com/");
        c.Timeout = TimeSpan.FromSeconds(15);
    });
}
else if (messagingProvider.Equals("Console", StringComparison.OrdinalIgnoreCase))
{
    services.AddScoped<IMessageSender, ConsoleMessageSender>();
}
else
{
    throw new InvalidOperationException($"Unknown Messaging:Provider '{messagingProvider}'. Use 'Console' or 'Twilio'.");
}

// ---------- New services ----------
services.AddScoped<IProfileService, ProfileService>();
services.AddSingleton<IOrderNotifier, OrderNotifier>();   // singleton is fine: it only holds the (singleton) queue
services.AddSingleton<IFileStorage, LocalFileStorage>();  // see the product-image files
```

`using` needed: `Infrastructure.Background`, `Infrastructure.Messaging`, `Infrastructure.Notifications`,
`Infrastructure.Storage`, `Infrastructure.Identity`, `Microsoft.Extensions.DependencyInjection`.

## 2) appsettings.json  (no secrets)

```json
"Messaging": {
  "Provider": "Console",
  "Twilio": { "WhatsAppFrom": "+14155238886" }
}
```

## 3) User secrets (only when you switch to Twilio)

```json
"Messaging": {
  "Provider": "Twilio",
  "Twilio": {
    "AccountSid": "ACxxxxxxxxxxxxxxxx",
    "AuthToken": "xxxxxxxxxxxx",
    "SmsFrom": "+1xxxxxxxxxx"
  }
}
```
(merge into the "Messaging" section you already have, keep valid JSON commas)
