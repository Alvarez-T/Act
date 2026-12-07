# YFex.Offline — Design

> Status: building 2026-10-03 · prefix ⚑O1–O43 · open 9 · next O-P4f
> Kind: infrastructure library · Repos: YFex, YFex.Offline · Origin: 2026-10-02, the user asked for offline operation on a lone computer and on a shop LAN with a trusted broker machine

## Now

- next: O-P4f — broker choice, site time table and `time.*` findings, `YFex.Hosting`, 30-terminal benchmark, TLS negative tests
- waiting on user: ⚑O4–O8, ⚑O10, ⚑O33, ⚑O42, ⚑O43
- blocked: O-P5 by ⚑O7
- todo: ecosystem fit rows for the libraries the design does not name yet

## Goal

YFex.Offline is the offline operating model: connectivity modes (`Central` → `Site` → `Standalone`), offline authority
(`.OnOffline<T>()` + `.Offline(...)`), signed envelopes with installation sequence and trusted time, custody and receipts,
budgets and unique claims, the site feed, offline login, central reconciliation "as of" when work happened, and the broker
services on a store PC that runs no app code (12 §1, 12 §2). It removes the live defects of the old offline code (lost
queued sales, duplicate sales, replays as the wrong person or scope, unsigned rule data, no offline login).
Not: installation identity, keys, trust, peer channels, bundles and pairing (YFex.Installations); the clock (YFex.Time);
link state and discovery (YFex.Networking, Messaging.Rpc); keys and signatures (YFex.Cryptography).

## Files

| File | Answers |
|---|---|
| [01-current-state-and-inventory.md](01-current-state-and-inventory.md) | what existed on 2026-10-02 (outbox, caches, CallContext, rule sync, approvals, encryption), defects F1–F13, vocabulary |
| [02-topologies-and-configuration.md](02-topologies-and-configuration.md) | situations, installation vs tenancy vs actor, roles and modes, why a broker and not a local server, upstream route, broker choice, signed site manifest, composition roots, pharmacy deployments |
| [03-trust-enrollment-pairing.md](03-trust-enrollment-pairing.md) | superseded by installations 02/04/05 except goals (§1) and alternatives (§8): keys, tenant CA, mutual TLS, assertion, enrollment, pairing, revocation |
| [04-connectivity-and-failover.md](04-connectivity-and-failover.md) | `IConnectivity`, discovery, routing per mode, hysteresis, in-doubt calls, custody chain, scenarios, split brain |
| [05-protecting-offline-data.md](05-protecting-offline-data.md) | threats, signed bundles, encryption at rest, trusted clock and site time, offline login, replay and rollback defences, `OfflineProvenance`, validity defaults |
| [06-offline-authority.md](06-offline-authority.md) | authority ladder, `.OnOffline<T>()` + `.Offline(...)`, facts vs requests, budgets and unique claims, site feed, approvals per level, authorization, rules and tenancy offline |
| [07-what-runs-where.md](07-what-runs-where.md) | matrix per component × mode, the broker process, central down with internet up, what the broker keeps and never keeps |
| [08-sync-reconciliation-conflicts.md](08-sync-reconciliation-conflicts.md) | envelope and receipts, central reconciliation pipeline, sync order, conflict catalog, priorities, findings and review queue |
| [09-pharmacy-scenarios.md](09-pharmacy-scenarios.md) | eleven end-to-end scenarios S1–S11 in YFex.Farma |
| [10-pitfalls-and-testing.md](10-pitfalls-and-testing.md) | pitfalls, shop-LAN operations checklist, multi-installation test harness, performance budgets |
| [11-phases-and-acceptance.md](11-phases-and-acceptance.md) | working rules, dependencies on other designs, what each phase builds and its acceptance, docs to update |
| [12-why-model-and-example.md](12-why-model-and-example.md) | why (the two offline situations, the defects), the mental model and its four rules, one example end to end, what it builds on, questions outside the decision table |
| [13-decisions-o1-o33.md](13-decisions-o1-o33.md) | the full text of ⚑O1–O33 as first written, with their dated notes |
| [14-phase-4-decisions.md](14-phase-4-decisions.md) | the full text of ⚑O34–O41 (Phase 4 list D1–D8), the ⚑O35 feed-ordering refinement and the 4e sub-spec |
| [decisions.md](decisions.md) | every ⚑O decision |
| [log.md](log.md) | what was decided and built, when, commits, tests; [log-archive.md](log-archive.md) holds the build entries of pushed phases |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| O-P0 | built 2026-10-03 | ⚑O9, ⚑O16, ⚑O22 | fixes of the existing defects F1, F2, F3, F5, F12 and the scope half of F4 (storage key, associated data, idempotency header, captured scope, replay order) | 11 §3.1 acceptance |
| O-P1 | pushed 2026-12-04 | O-P0, ⚑O2, ⚑O3, ⚑O21 | core `YFex.Offline` types, repo `YFex.Offline`: envelope codec and sequence, Offline bundle kinds, `IConnectivity` with hysteresis, `AddYFexOffline`, testing harness | 11 §3.2 acceptance |
| O-P2 | pushed 2026-12-04 | O-P1, ⚑O11, ⚑O14, ⚑O18, ⚑O23 | `YFex.Offline.Central`: `SiteManifest`, `OfflineLimits`, `Sites.Commands.Configure`, allowance bundles, delivery receipts; signed rule data | 11 §3.3 acceptance |
| O-P3a | pushed 2026-12-04 | O-P2, ⚑O13 | declarations: Cqrs feature slot, `ErrorKind.Unavailable`, `.Offline(...)`, `OfflinePolicyTable` | 11 §4 acceptance |
| O-P3b | pushed 2026-12-04 | O-P3a, ⚑O12 | offline login: verifiers, lockout, signed sessions, offline profile, limit keys | 11 §4 acceptance |
| O-P3c | pushed 2026-12-04 | O-P3b, ⚑O16 | terminal envelopes, replay and the relay transport | 11 §4 acceptance |
| O-P3d | pushed 2026-12-04 | O-P3c, ⚑O15, ⚑O17 | central reconciliation, findings, review queue, approvals as of the decision | 11 §4 acceptance |
| O-P3e | pushed 2026-12-04 | O-P3d | durable stores `YFex.Offline.Data`, acceptance scenarios, property test, benchmarks | 11 §4 acceptance |
| O-P4a | pushed 2026-12-04 | O-P3e, ⚑O31 | broker plumbing: `YFex.Offline.Broker`, the four `offline.*` channels and their codec, request ledger, pushes with catch-up, `OfflineBrokerLink` | 11 §5 build order 4a |
| O-P4b | pushed 2026-12-04 | O-P4a, ⚑O34, ⚑O40, ⚑O41 | site sessions: sealed verifier bundle, broker verification with lockout and TPM re-wrap, broker-signed sessions, step-up records | 11 §5 build order 4b |
| O-P4c | pushed 2026-12-04 | O-P4b | custody: site journal, signed receipts R1/R2, forwarding in site-sequence order, hand-over from `Standalone` | 11 §5 build order 4c |
| O-P4d | pushed 2026-12-04 | O-P4c, ⚑O38, ⚑O39 | coordination: reservations from the site grant, broker-signed slices, unique claims, `ApprovalTokenKind.Site` + daily cap, `IFactReconciler<T>` | 11 §5 build order 4d |
| O-P4e | pushed 2026-12-04 | O-P4d, ⚑O35 | site feed: broker ordering, ranking snapshot, `ISiteFeedProjection<T>`, peer-to-peer latest-wins without the broker | 11 §5 build order 4e |
| O-P4f | planned | O-P4e, ⚑O2, ⚑O36, ⚑O37 | broker choice (ranking, `Active`/`Standby`, pinning, hysteresis), site time table + `time.*` findings, `YFex.Hosting` with the architecture test, 30-terminal benchmark, TLS negative tests on the channels | 11 §5 acceptance list |
| O-P5 | blocked 2026-12-04 by ⚑O7 | O-P4f, ⚑O7, ⚑O32, [I-P5](../installations/README.md) | offline behaviour of provisional installations, chaos and property suites, operations checklist, status bar and review-queue UI, handheld off-site rule and presence record | 11 §6 acceptance |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used | namespace `YFex.Offline` (modes, provenance, envelope types); core `YFex.Installations` bundle types | ⚑O1 |
| YFex.Installations | used | identity, keys, trust, enrollment, peer channels, relay, bundle gossip, pairing | ⚑O4, ⚑O5, ⚑O8, ⚑O25–O31 |
| YFex.Cryptography | used | storage encryption, `SignedPayload`, `HashChain`, `PasswordHashing`, `RecipientSealing` | ⚑O9 |
| YFex.Time | used | `TrustedTimeProvider`, `TrustedInstant`, site and peer anchors | ⚑O10, ⚑O36 |
| YFex.Networking | used | `INetworkConditions`, `EndpointHealth`, `Hysteresis`, discovery | ⚑O6 |
| YFex.Messaging | used | RPC to central, outbox replaced by envelopes, idempotency header | ⚑O16 |
| YFex.Cqrs | used | typed feature slot for `.Offline(...)`, `ErrorKind.Unavailable` | ⚑O13 |
| YFex.Authorization | used | signed permission snapshot, device and site approval tokens, as-of approver check | ⚑O15 |
| YFex.Authentication | used | site credential source and verifier bundle, offline sign-in bridge, step-up | ⚑O12, ⚑O34, ⚑O40, ⚑O41 |
| YFex.Rules | used | signed rule data, `OfflineFacts` situation through `YFex.Offline.Rules` | ⚑O11, ⚑O18 |
| YFex.Data | used | durable central stores in `YFex.Offline.Data` | ⚑O17 |
| YFex.Persistence | used | encrypted local stores (storage key ring) | ⚑O9 |
| YFex.Actors | used | actor in envelopes and sessions, capture and restore on replay | — |
| YFex.Hosting | used | the broker runs as a module of the shared generic service host | ⚑O20 |
| YFex.Logging | fits | logs reach central through the Installations relay, not through Offline | ⚑O19 |
| YFex.Audit | fits | audit batches through the relay; findings as evidence | ⚑O19 |
| YFex.Privacy | fits | personal fields sealed for central in envelopes and the site feed | ⚑O23 |
| YFex.Inference | fits later | a local model on the broker's host for suggestions | ⚑O33 |

## Requests

None.
