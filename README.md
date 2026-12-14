# CSweet.TaxFiling.Contracts

Version 0.1.0 · .NET 10 · synthetic simulation only

`ReviewPacket` carries a reviewed tax year, edition, canonical numeric federal rows and at most one state row. There are no banking, attachment, agent chat, identity, agency credential, payment or destination URL fields. Use synthetic data only. No real government submission is supported.

Create a long-lived `FilingClient` with an explicitly chosen operator origin, instance UUID and per-account credential. An HTTPS origin is required. A literal loopback HTTP endpoint requires an explicit local-test opt-in on both sides. Keep credentials outside browsers, agents and source control. The operator sees the projected numbers when staging. Use a separate server per trust boundary.

1. Confirm `InfoAsync` identifies the expected simulation operator and edition.
2. Persist a stable case UUID per household or entity and a request UUID per attempt before calling `StageAsync`. Retry an interrupted stage with the same UUIDs and original content.
3. Review the local draft, verify the digest with the matching TaxEngine and explicitly approve as each required participant. An agent must never possess approval credentials.
4. Read the receipt using `ReadAsync`. Persist the `ChangesAsync` cursor after handling a page. Changes are historical hints. Re-read current state before acting. A stalled outcome can be checked by the filer with `ReconcileAsync`.
5. Stage a linked state worksheet separately after the matching simulated federal acceptance. Verify each jurisdiction independently.

Run `dotnet test -c Release` and `dotnet pack src/CSweet.TaxFiling.Contracts -c Release`. Version pins in TaxEngine, TaxFilingService and its CLI must match. The service repository's `scripts/Test-Release.ps1` builds and verifies packages with a clean cache.

