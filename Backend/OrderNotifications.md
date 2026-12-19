# Order notifications

Order events are published in process after the order changes have been saved. Email and customer-message handlers enqueue delivery through the background queue. Events are not persisted, so a process crash between the database save and event handling can lose a notification. A transactional outbox is recommended for production.

Admin new-order recipients are configured with `Notifications:AdminEmails`. Customer messages use the profile's selected notification channel and E.164 phone number. Phone numbers are not verified with OTP.
