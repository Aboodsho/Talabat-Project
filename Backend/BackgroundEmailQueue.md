# Background email queue

Email and customer message requests enter an in-memory bounded queue with a capacity of 500 and are processed by up to four workers. Failed sends are retried up to three times, after 2 seconds and then 10 seconds.

The queue is held only in application memory. Jobs still waiting when the process crashes or restarts are lost. Production deployments that require durable delivery should use an outbox, Hangfire, or another persistent job queue.
