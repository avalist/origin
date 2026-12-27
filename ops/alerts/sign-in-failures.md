# Repeated sign-in failures

Synthetic local rule for [r1.json](r1.json). It is not an approved production threshold, and nothing evaluates it outside the tests.

**Fires when** 20 or more sign-ins fail within 5 minutes. **Owner:** technical owner.

1. Search the audit records for failed sign-ins in the window. They give the account ID, reason code and trace ID. Attempts with an unknown email appear only in the `origin.auth.sign_ins` metric.
2. If one account is targeted, check with that operator. Reset or revoke the account with the operator command if it may be compromised.
3. Use a record's trace ID to find the related request and log records.