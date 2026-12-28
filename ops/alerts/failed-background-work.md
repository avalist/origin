# Failed background work

Synthetic local rule for [failed-background-work.json](failed-background-work.json). It is not an approved production threshold, and nothing evaluates it outside the tests.

**Fires when** an item fails for good, or an item has waited for 15 minutes or more. **Owner:** technical owner.

1. Check `/health` of the background worker, and whether `Operations:RecoveryHold` is `off`. No background work runs during a hold, so waiting items are expected then.
2. Open งานที่ล้มเหลว in the admin portal. The list shows each item's type, status, attempts and error code, and ส่งทำใหม่ also shows its module and ID. `GET /api/v1/admin/failed-work` returns the same list. Search the worker's logs for the item ID to find the trace.
3. Read the error code:
   - `worker_lost` means that the worker stopped during every attempt. Find out why before a replay, because the item can stop it again.
   - `unknown_type` means that the worker has no handler for the event. Deploy the matching worker first.
   - `timeout` and `handler_failed` name the kind of failure. Any other code comes from the handler.
   - In the `notification` module the code says how sending an email ended: `smtp_` and the status, `timeout`, `connection`, `tls` or `authentication`. `smtp_550` often means a wrong address, so correct the operator first. `email_off` means that the worker has no email provider.
   - After `timeout` or `connection` the email may have been sent. The table `notification.email_attempts` shows `unknown` or `started` for such an attempt, and a replay can then send a second copy.
4. Correct the cause, then replay the item with a reason. Handlers that already succeeded are skipped, but a call to another system can happen twice.
5. An item in the state `quarantined` was saved in another recovery period and does not fire this rule. Replay it only after checking that its work is still wanted.
