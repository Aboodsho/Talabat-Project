# SMS and WhatsApp messaging

Set `Messaging:Provider` to `Console` (default) or `Twilio`. Twilio credentials belong in user-secrets; `AccountSid`, `AuthToken`, `SmsFrom`, and optional `WhatsAppFrom` settings are validated at startup when Twilio is selected.

Customer messaging uses the profile's `NotificationChannel` and E.164 `PhoneNumber`. Phone numbers are not verified with an OTP, so delivery may fail or go to an incorrectly entered number.
