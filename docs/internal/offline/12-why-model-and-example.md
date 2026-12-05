# 12 — Why, model and example

The opening sections of the old README, moved here in the doc-format migration.

## 1. Why

"Offline" is two different situations (user, 2026-10-02):

1. **One computer alone**, no connection at all: a checkout whose cable was cut.
2. **A shop LAN with a more trusted machine** (the manager's PC) that the other terminals use while the central server is
   unreachable. This must be configurable, and the local communication must be secure. The user's refinement: central's server code
   must **not** be installed on a store PC. The local machine keeps keys safely and handles auth, tokens and permissions. It is a
   **broker**, not a second application server ([02](02-topologies-and-configuration.md) §3).

YFex already queues commands (`IQueueable`) and serves cached queries (`ICacheable`), but it knows only one server and one boolean
"connected". The inventory ([01](01-current-state-and-inventory.md)) also found live defects in today's offline code:

- **F1:** the "OS key store" storage key changes on every restart (randomized DataProtection output used as key material). After a
  restart during an outage, **queued sales silently disappear**.
- **F3:** the outbox idempotency key never reaches the server, so a lost reply plus a replay gives a **duplicate sale**.
- **F4:** replays run as **whoever is logged in at replay time, in the scope of replay time**. Ana's sales become Bruno's, and a
  manager's laptop can replay store 7's sales into store 8.
- **F6/F10:** cached rule tables and the designed permission snapshot are **unsigned**. The validity checks use the device clock.
- **F7:** offline approvals are checked against the **replay** time. A Friday approval replayed on Monday fails.
- **F8:** there is **no offline login**, so nobody can open the shop without internet.
- **F14/F15** (found in Phase 0): the client never used the durable outbox, and the client's `Encryption` options were never
  read.


## 2. The mental model

```
              ┌────────────────────────────── CENTRAL (the only place app server code runs) ──────────────────────────────┐
              │ tenant CA · signs bundles (manifest, revocations, snapshots, rule data, budgets, verifiers) ·             │
              │ reconciles envelopes "as of" when they happened · review queue                                           │
              └───────────────▲───────────────────────────────────────────────────────────────────▲────────────────────────┘
       envelopes, evidence    │  signed bundles, receipts                                          │ direct (no broker)
          ┌───────────────────┴──────────────────────────┐                                         │
          │ SITE BROKER (PC-GERENTE, generic service,     │◄──── mTLS (tenant CA) ────┐             │
          │ no app code, keys in the TPM)                 │                           │             │
          │ sessions · permission answers · approvals ·   │                           │             │
          │ budgets · unique claims · custody · site feed │                           │             │
          │ · time · log/audit relays                     │                           │             │
          └───────────────────────────────────────────────┘                           │             │
   TERMINALS (where offline business decisions run, with the app's OnOffline<T> handlers):
        mode Central ──(central unreachable)──► Site ──(broker unreachable)──► Standalone
        every decision = signed envelope (installation, sequence, actor, scope, versions, trusted time)
        alone: signed snapshot ≤ 72 h · own budget slice · device-signed approvals (capped, flagged)
```

Four rules make it safe:

1. **Signatures for integrity, device keys for confidentiality, central re-validation for honesty** ([05](05-protecting-offline-data.md) §1).
2. **Time is a soft bound, budgets and claims are the hard bound.** A trusted clock that never goes backward, plus pre-granted,
   partitioned budgets, lets several terminals decide at once without double spending ([05](05-protecting-offline-data.md) §4,
   [06](06-offline-authority.md) §4).
3. **Facts are accepted and flagged, requests can be refused.** A sale that happened offline cannot be undone by rejecting it at sync
   ([06](06-offline-authority.md) §3, [08](08-sync-reconciliation-conflicts.md)).
4. **The broker coordinates, terminals decide, central rules.** No app code and no central secret ever sits on a store PC
   ([02](02-topologies-and-configuration.md) §3).

## 3. One example, end to end

```csharp
// ✍ Dev writes — aggregate configuration (the record keeps IQueueable; OnOffline<T> already exists)
b.Command<FinalizarVenda, Recibo>()
    .RequirePermission(VendaPermissions.Values.Finalizar)
    .OnOffline<FinalizarVendaOffline>()                                  // runs on the checkout
    .Offline(offline => offline
        .RecordsFact()
        .Consumes(FarmaAllowances.ConvenioCredito, subject: c => c.ConvenioId, amount: c => c.TotalConvenio));

// ✍ Composition root of a terminal (identity, keys and friends come from YFex.Installations)
services.AddYFexInstallations(installations => installations
    .Application("farma-pdv", version).Terminal().UseWindowsKeyStore().EnrollAt(centralUri).Peers());
services.AddYFexOffline(offline => offline.Terminal());
services.AddYFexMessagingRpcClient(rpc => rpc.UseInstallationAssertion().UseOffline());
// Site broker: no code — the generic YFex.Offline.Broker service, enrolled once with a code (02 §5.1)
```

**Result:** online, the sale goes to central as today, now with an idempotency key. During an ISP outage, the checkout switches to
`Site` mode after about 15 s. Ana signs in with her operator code and PIN, which `PC-GERENTE` verifies. The checkout runs
`FinalizarVendaOffline` itself. The broker first reserves the agreement credit from the store's budget, then takes custody of the
signed envelope. A manager approval is verified by the broker and signed by it. A store price change made by the manager reaches the
other checkouts through the site feed within seconds. If `PC-GERENTE` is switched off, the checkout keeps selling alone within its own
budget slice and with device-signed approvals. When the internet returns, revocations come down first, evidence goes up, then the
envelopes in sequence order. Central re-checks each one **as of the moment it happened** (who Ana was, which price table, which
approval), applies every sale once, and puts anything odd in one grouped review item.

## 4. What it builds on

Decisions marked **⚑O#** need user confirmation before any code change ([decisions.md](decisions.md)). No NuGet package is added:
cryptography comes from YFex.Cryptography, time from YFex.Time, network conditions from YFex.Networking, and identity, keys, trust,
peer channels and signed bundles from YFex.Installations, all BCL-only.
**Audience:** the user first, then the sessions that implement the phases. Read the README, then the file your phase needs
([11-phases-and-acceptance.md](11-phases-and-acceptance.md)).
**Normative vs sketch:** names in code blocks are normative unless marked `// (sketch)`. Where a type now lives in another library,
the source of that library wins over the code blocks here.
**Builds on:** YFex.Installations ([../installations](../installations/README.md), I0–I4 built), YFex.Cryptography
([../cryptography](../cryptography/README.md), Phases 0–3 built), YFex.Time ([../time](../time/README.md), T0–T3 built), YFex.Networking
([../networking](../networking/README.md), Phases 0–6 built), authorization consolidation (⚑Z3 actor ✅, ⚑Z9 snapshot — signed
version in 3b, ⚑Z12 approvals — 4b), validation D29 (CallContext) and D34 (offline approvals), audit 05–06 (device journal, node
chains), logging 05 (clocks), privacy 05 (root keys, sealed values, offline intake).

Notes kept from the old README (2026-10-03 to 2026-10-14):

**Phase 0 DONE (2026-10-03):** F1, F2, F3, F5, F12, F14, F15 and the scope half of F4 are fixed in code — log in
[the log](log-archive.md).

**Cryptography change (2026-10-04):** every cryptographic mechanism this design uses now comes from the shared library
**YFex.Cryptography** ([../cryptography](../cryptography/README.md), approved ⚑K1–K18). Encryption at rest already runs on it
(cryptography Phase 0): the storage key is the key ring `device/storage` wrapped by `CngRootKeyProvider` (TPM first, now in
`YFex.Cryptography.Windows`), values are sealed value v3 (`0x03`), and the `0x01`/`0x02` values and `.storage-key` file of
offline Phase 0 stay readable ([05 §3](05-protecting-offline-data.md), [the log](log-archive.md) 2026-10-04).
Envelopes and offline verifiers use the library's `SignedPayload`, `HashChain` and `PasswordHashing` (cryptography Phases 2–3,
✅ 2026-10-05). The core types `Hash256`, `KeyId`, `DetachedSignature` exist.

**Installations change (2026-10-05, ⚑N6; confirmed 2026-10-07; I0–I4 built by 2026-10-14):** installation identity, keys,
enrollment, the tenant CA operation, peer validation ("friends"), the signed-bundle format with version floors, offline pairing and
the site-mesh substrate (peer endpoint, channels, relay, bundle gossip, site/peer time transport) moved to **YFex.Installations** —
design [../installations](../installations/README.md) (⚑I1–I20, mesh decisions ⚑O25–O30 and ⚑T13, all confirmed). Only pairing
(Installations I5) is not built yet. YFex.Offline keeps modes, authority, budgets, claims, envelopes, custody, the site feed,
offline login, reconciliation, the site time table and the broker services ([installations 06 §3](../installations/06-site-mesh.md)).

**Time and networking (2026-10-05 / 2026-10-07):** the trusted clock is **YFex.Time** (`TrustedTimeProvider`, `TrustedInstant`,
built T0–T3); the per-server link state is Messaging.Rpc `IServerConnection` and the machine's conditions are core
`INetworkConditions` / `EndpointHealth` (YFex.Networking ⚑N4). Offline defines no clock or link types of its own.

**Where the files stand (2026-10-14):** 03 is superseded by installations 02/04/05 (kept for goals and alternatives); 04 §2, 05 §2
and 05 §4.1 describe mechanisms now built elsewhere and carry pointer notes; 01 is the 2026-10-02 inventory and stays historical.

## 5. Questions outside the decision table

- ~~**Identity provider:** does YFex.Farma log in through an external identity provider, or through YFex accounts?~~ **Answered
  2026-10-17:** YFex.Offline stays independent of the identity provider, which differs per project (a future external provider,
  YFex accounts, or not decided yet). Offline login reads verifiers from a credential source chosen by the app; the built-in **operator
  credential** (operator code + offline secret, PBKDF2 verifier kept at central) is optional. When an app's online login never sees the
  secret (browser sign-in with an external provider), capturing it for the terminal's cached verifier is the app's job
  ([05](05-protecting-offline-data.md) §5).
- **Which store data must terminals keep warm** in their own caches for offline handlers (catalog, prices, stock, customers,
  agreements)? This is app configuration, not library ([07](07-what-runs-where.md) §4).
- **Fiscal contingency ownership:** confirm that the fiscal module (YFex.NFe) owns contingency emission and its deadlines, and only
  consumes YFex.Offline's mode, lanes and trusted clock.
- **Mobile/browser installations:** **Android handhelds decided 2026-10-20** (⚑O32, installations ⚑I26–I32): full offline terminals.
  **Blazor WASM** stays a `Central`-only client without site mode.
