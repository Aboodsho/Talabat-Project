# Production configuration (MonsterASP.NET / IIS)

Set these environment variables in the MonsterASP.NET control panel for the API application. Do not put SMTP credentials in committed settings files.

```text
ASPNETCORE_ENVIRONMENT=Production
Email__Provider=Smtp
Email__Smtp__Host=smtp.gmail.com
Email__Smtp__Port=587
Email__Smtp__Username=your-sender@gmail.com
Email__Smtp__Password=your-16-character-app-password
Email__Smtp__FromEmail=your-sender@gmail.com
Email__Smtp__FromName=Talabat Store
Frontend__BaseUrl=https://talabat-ecommerce.vercel.app
Cors__AllowedOrigins__0=https://talabat-ecommerce.vercel.app
```

Use the exact public frontend origin (scheme and host, with no path) for `Cors__AllowedOrigins__0`. Add additional origins as `Cors__AllowedOrigins__1`, etc. `Frontend__BaseUrl` is used to construct email confirmation and password reset links. Production has no localhost fallback. The API's shared `appsettings.json` intentionally does not select a mail provider; if production starts with `Email:Provider` missing or set to `Console`, it logs a startup warning and emails are only written to the application log. This warning does not stop startup.

For Gmail SMTP, enable 2-Step Verification and create an App Password. Use the same Gmail address for `Email__Smtp__Username` and `Email__Smtp__FromEmail`. Gmail's consumer sending limit is approximately 500 messages per day and may vary by account or Google's current policies.

## Verify delivery

1. Restart the API after setting the variables and check startup logs. There should be no warning that the provider is missing or set to Console.
2. Register a test account using an email address you can access.
3. Confirm that the confirmation email arrives and its link opens the deployed frontend. Check spam if needed.
4. Test `POST /api/auth/forgot-password` for that account and confirm the reset email arrives. Test `POST /api/auth/resend-confirmation` with an unconfirmed test account.
5. Check API logs for SMTP connection/authentication failures. The application masks recipient addresses in logs and does not log SMTP passwords or tokens.

Registration, forgot-password, and resend-confirmation all send through the same `IEmailService` registration. The first is queued after user creation; the latter two preserve the same successful API response whether the email belongs to an account or not.

## IIS forwarded headers

The API enables `X-Forwarded-For` and `X-Forwarded-Proto` processing before request logging, HTTPS redirection, CORS, and rate limiting. This lets rate-limit partitions use the forwarded client address when the hosting proxy is trusted by ASP.NET Core's forwarded-headers middleware. If the host uses a separate reverse proxy, configure that proxy as a trusted proxy/network using its documented address; do not trust arbitrary forwarded headers from the public internet.

## Development defaults

When `Email:Provider` is omitted, the API uses the Console sender. Development also has localhost-only defaults for the frontend link base URL and CORS origin. Production requires `Frontend__BaseUrl` and `Cors__AllowedOrigins__0` from environment configuration.
