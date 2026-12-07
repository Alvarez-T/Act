# 06 — The site mesh: evaluation and split with YFex.Offline

## 1. The proposal (time session, 2026-10-05, user's idea)

The user asked: can any installation bridge to central, can installations share caches and data, can they auto-detect friendly peers,
and can sharing be scoped by tenancy level? The answer given in chat, now written down and evaluated:

| Idea | Verdict | Why |
|---|---|---|
| any installation can bridge to central | ✅ for **signed or idempotent** traffic (relay) | a relay that cannot forge or read needs no trust; central verifies the producer |
| installations share data | ✅ only **central-signed bundles** and **producer-signed facts** | the receiver verifies the signature, not the messenger |
| installations share caches | ❌ never (⚑O28) | an unsigned `ICacheable` answer is one terminal's view; sharing it lets one compromised checkout poison every price |
| share budgets/credit/stock | ❌ never gossiped (⚑O27) | double spending needs a single writer: partitioned slices + an optional coordinator |
| auto-detect friendly peers | ✅ discovery automatic, **trust only from certificates + roster** (⚑O30) | the network can be spoofed by anyone on the Wi-Fi |
| scope sharing by tenancy level | ✅ per channel, in the signed roster (⚑O29) | relays tenant-wide, facts site-wide, personal data never readable |
| peers as time sources | ✅ as **unauthenticated** fill-in (⚑T13) | like NTP: better than nothing, never for security |

## 2. Channel by channel

| Channel | What travels | Who may answer | Integrity comes from | Where the logic lives | Phase |
|---|---|---|---|---|---|
| **time** | `TimeReply` (received, sent, uncertainty, flags, stratum) | any friend in `FriendScope` with stratum < mine | YFex.Time rules (stratum, never pull back, unauthenticated flag) — **not** from the peer | transport + `ITimeSource`s: Installations; voting/rules: YFex.Time; site time table + findings: Offline | I4 |
| **relay** | opaque signed items → central (log batches, audit batches, offline envelopes, receipts, findings) | any friend that `ReachesCentral` | producer's signature, verified at central; idempotency id deduplicated at the friend and at central | Installations (forward, hold, retry); owners (format, verify at central); Offline adds **custody receipts** R1/R2 on top | I4 |
| **bundles** | central-signed bundles (roster, revocations, manifest, rule data, snapshots for this installation only, allowances) | any `SameSite` friend that holds a newer version | central's signature + **version floors** | Installations (`IBundleStore`, gossip); owners (payloads) | I4 |
| **facts** (`offline.feed`) | producer-signed append-only facts (`SharedWithSite` envelopes: price override, product blocked, customer registered) | any `SameSite` friend; ordering by the coordinator if present | producer's evidence signature; meaning checked by the receiving terminal's `ISiteFeedProjection<T>` within central's guardrails (⚑O23) | Offline (meaning, projection, guardrails); Installations (transport, dedupe by id) | Offline 4 |
| **signed store decisions** | site approvals, site sessions, budget slices, unique claims | **only the coordinator** (the broker, or the roster's named coordinator) | coordinator's evidence signature, verified as of the operation time | Offline | Offline 4 |
| **scarce resources** | — | — | partitioned slices (⚑O14) + coordinator; without it **accept and flag** at reconciliation | Offline | Offline 3–4 |
| **query caches** | — | — | not offered (⚑O28) | — | — |

> **As built (I4, 2026-10-14; 08 §5):** `time` = `PeerTimeChannelHandler` + `SiteAnchorTimeSource` / `PeerTimeSource` slots
> (`UseSiteAnchor()`, `UsePeerTime()`); `relay` = `InstallationRelay` (both ends) + `.Central` `CentralRelayIngress` + `.Rpc`
> `IInstallationCentralLink`; `bundles` = `BundleGossip` (beacon-triggered pulls, announcements, audience check before offering, `Carry`
> for site members) + central pulls over RPC. Consumers (Logging, Audit, Offline) are their sessions' work.

### 2.1 Relay in detail (why "any friend" is safe)

```
 CAIXA-01 (cable to the router fine, firewall blocks its internet)      PC-GERENTE (reaches central over the store's 4G)
   audit batch head signed by CAIXA-01's evidence key ──relay──►  holds it (bytes only), forwards on its own RPC connection
                                                                     central: verifies CAIXA-01's signature + chain continuity
   ◄── DeliveredToCentral (central's ack carried back on the channel)
```

- The friend sees **metadata** (producer id, kind, size, id) and nothing else: personal fields inside are already sealed to central
  (`RecipientSealing`, [privacy 05 §5.5](../privacy/05-redaction-and-cryptography.md)).
- A malicious friend can **drop or delay** (the producer keeps its copy until central's ack — custody rule, [offline 04 §5](../offline/04-connectivity-and-failover.md)), never
  forge (signature) or replay (id deduplicated at central).
- Tenant-wide default: a terminal of Loja Norte visiting? Only if both are on the same LAN, which normally never happens between
  stores; the default exists for the regional laptop and for multi-store buildings (a shopping centre with two FarmaViva kiosks).

### 2.2 Bundle gossip in detail

- Beacons carry the roster version; a friend with an older version asks on `bundles` for "everything newer than my floors for kinds
  K". Bundles addressed to **one installation** (a permission snapshot of Ana for CAIXA-02) are never offered to others (audience
  check before sending, not only at receipt).
- A revocation reaches every friend within one beacon interval + one request, even when central is unreachable for some of them.

### 2.3 Time in detail (⚑T13 amends T12)

| Source on CAIXA-02 | Authenticated | Can anchor | Usable for security (`IsUsableForSecurity`) |
|---|---|---|---|
| central (RPC, built) | yes | yes | yes |
| PC-GERENTE broker (`UseSiteAnchor`, peer channel, mTLS) | yes, **inherits** the broker's flags/uncertainty ([time 03 §2](../time/03-site-time.md)) | yes | only when the broker itself is authenticated-anchored |
| a friend terminal (`UsePeerTime`) | **no** (a shop device whose clock the same person can change, [time 03 §4](../time/03-site-time.md)) | **T13: yes, as an unauthenticated candidate** (like NTP): only replies from anchored peers (no `Unanchored` flag, stratum < 16); `Authenticated = false` even over mTLS. Unanchored or stratum-16 replies stay evidence-only | **never** |
| NTP / HTTPS Date | no | yes (fill-in) | never (T3) |

What T13 changes: before, a terminal alone on a LAN without internet and without broker had **no estimate** beyond its device clock;
now it can follow the majority of its anchored friends for display, fiscal `dhEmi` estimates and log ordering, flagged
`Unauthenticated`. What it does not change: NTP-class sources never pull time back (T10: an unauthenticated correction of ≥ 2 s
backward is refused with `SourcesDisagree`), and they never make security usable (T11).

**How YFex.Time implements it (confirmed by the time session, 2026-10-07):**

- Today `TimeSelection.ToCandidate` makes every `TimeSourceKind.Peer` reply evidence-only. T13 changes only that rule: an anchored
  peer's reply becomes an eligible candidate that is always unauthenticated.
- Precedence needs no new code. In `TimeSelection.Choose`, authenticated candidates (central, broker) always win. With three or more
  unauthenticated answers, the Marzullo vote applies. **Consequence:** peers vote **together with NTP**, not only when NTP is silent.
  If the user wants peers strictly after NTP, YFex.Time needs a small per-kind priority (sub-option of ⚑T13).
- "≥ 2 trustworthy peers raise `RollbackDetected`" ([time 03 §4](../time/03-site-time.md)) is **not implemented**; today peers raise only `SourcesDisagree`. It
  would need a peer-evidence hook in YFex.Time.
- Installations implements the core `ITimeSource`. t1/t4 come from `device.GetTimestamp()` around the exchange, and the server side
  answers with `TimeProvider.CreateTimeReply(receivedTimestamp)`. On the `time` channel the wire is an explicit versioned form like
  `CentralTimeWire` (version byte + `TimeReply.TryWriteBytes`), never MemoryPack (it copies unmanaged structs as raw memory). Tests
  use `YFex.Time.Testing` (`FakeDeviceClock`, `FakeTimeSource`) and the pattern in `YFex.Time.Tests/SiteTimeTests.cs`.
- The time session updates the time decisions (⚑T13) and [time 03 §2](../time/03-site-time.md)/[03 §4](../time/03-site-time.md) and the code after approval. **Done in I4 (2026-10-14)** for the rule itself (no
  Time session was running): `TimeSelection.ToCandidate` and the ⚑T13 row and [time log](../time/log.md) 2026-10-14 ⚑T13; the [time 03](../time/03-site-time.md) prose (sections 2 and 4) still describes the earlier
  plan (broker health probe, peers evidence only) and is marked there.

## 3. What stays in YFex.Offline (and what it gets from here)

| Offline keeps | Offline gets from Installations |
|---|---|
| `ConnectivityMode`, `IConnectivity` (composes `IServerConnection` + `INetworkConditions` + friend reachability) | `IInstallationFriends` (is the broker a friend and reachable? does any friend reach central?) |
| `SiteTopology`, `UpstreamRoute`, `SiteManifest` (now citing the roster version), `OfflineLimits` | roster, bundle store, verifier, floors |
| `.OnOffline<T>()`, `.Offline(...)`, facts vs requests, findings, review queue, reconciliation as of | — |
| `OfflineAllowance` budgets, unique claims, coordinator choice semantics (⚑O14, ⚑O27) | the coordinator's identity from the roster (`Role = SiteBroker` or a named entry) |
| `OfflineEnvelope`, installation sequence (`HashChain`), custody + signed receipts R1/R2 | evidence key (`IInstallationKeyStore`), relay channel, peer channels |
| site feed meaning + `ISiteFeedProjection<T>`, guardrails (⚑O23) | `offline.feed` channel transport |
| offline login, site sessions, `ApprovalTokenKind.Site` issuing at the broker | peer channels, evidence key |
| site time table + findings ([time 03 §3](../time/03-site-time.md)) | `TimeReply` from every friend's probe on the `time` channel |
| broker services and the generic broker host (⚑O20) | peer endpoint, TLS helpers, enrollment (`IInstallationEnrollment`; the installer comes later as YFex.Installer) |

**What Offline took (Phases 1–3, as of 2026-10-19):** `IInstallationFriends` for `Reachability` (`OfflineConnectivity`), the roster and
`BundleStore` with floors for its manifest, allowances and publisher endorsement (`OfflineBundles()`, `PullableOfflineBundles()`), the
evidence key for envelopes, sessions and delivery receipts, the `relay` channel for `offline.session` / `offline.envelope` /
`offline.delivery` items (central `IRelayItemConsumer`s) and `BundleStore.Accepted` for automatic delivery receipts. Phase 4 adds the four
`offline.*` peer channels (⚑O31) and the diagnostics summary for the broker ranking.

## 4. Why no automatic election (⚑O2, ⚑O27 restated for the mesh)

With every terminal able to talk to every other, "elect a coordinator when the broker is off" looks free. It is not: two checkouts on
both sides of a flaky switch would both win, and both would hand out the same agreement credit. A pharmacy cannot run a consensus
protocol's failure modes. The roster names the coordinator (normally the broker; optionally a standby that a manager promotes with a
signed site action); without a coordinator, terminals spend **their own pre-cut slices** and exclusive claims are **accepted and
flagged** at reconciliation. The mesh changes only *how messages travel*, never *who decides*.

> **2026-10-15 (Offline ⚑O2, confirmed by the user):** the coordinator is chosen **automatically by central while online** and saved in
> the roster: every eligible PC runs a dormant `SiteBroker` installation, central ranks them and marks one `Active`, the others
> `Standby`; an admin may pin one; nothing changes during an outage ([offline 02 §4.1](../offline/02-topologies-and-configuration.md)). Asks of this library (for Offline Phase 4):
> terminals report friend reachability to central, firewall-rule presence in diagnostics (I5), and ⚑I25 for every listening candidate.
> **✅ Built 2026-10-19** (08 §5): diagnostics reports (`ReportDiagnostics()`, signed relay item `installations.diagnostics`, central
> `CollectDiagnostics()` + `SummarizeAsync`), the Windows firewall check of the rule "YFex Installations peer" (`CheckWindowsFirewall()`),
> and ⚑I25 decided as a software transport key for listeners with a hardware evidence key.

## 5. Scenarios at Loja Centro (mesh = `AllInstallations`)

| Time | Event | With the mesh |
|---|---|---|
| 09:00 | normal day | terminals talk to central directly (⚑O3 `CentralFirst`); friends exchange beacons; the roster v42 is everywhere |
| 10:12 | CAIXA-01's route to the internet fails (switch port VLAN mistake), LAN fine | CAIXA-01 stays `Central` for **relay** (its log/audit batches go via PC-GERENTE or CAIXA-02) but its own RPC is down → Offline decides the mode (Site via broker) |
| 11:30 | admin revokes the stolen spare PC at central | revocation bundle v17 reaches PC-GERENTE online, then CAIXA-01 through `bundles` gossip within ~5 s |
| 14:00 | ISP outage | Offline `Site` mode; time from the broker (inherits its last central anchor); relay holds items |
| 15:10 | manager shuts down PC-GERENTE | Offline `Standalone`; CAIXA-01/02 keep `time` from each other (T13, unauthenticated), facts already shared stay, new facts wait for the coordinator or are shared peer-to-peer if the roster allows `offline.feed` without coordinator |
| 16:05 | internet back on CAIXA-02 only (its 4G fallback) | CAIXA-02 `ReachesCentral` → CAIXA-01 relays its held batches and envelopes through CAIXA-02; custody receipts come back from central |

## 6. Costs and limits

- **Firewall:** every listening terminal needs an inbound rule (TCP 7443) — future YFex.Installer work (the technician until then), checked by YFex.Networking; this is why
  ⚑O25 defaults to `BrokerOnly`.
- **TPM signatures:** one beacon per 5 s per listening installation (≈ 0.6 % of one core on a TPM at 30 ms); verifying is software.
- **Connections:** full mesh at a 10-terminal site = 45 TLS connections, idle-closed after 2 min; channels open them lazily.
- **Not a replication framework:** no business tables are synchronized; bigger stores that want a local database replica need a
  separate design ([offline 02 §7](../offline/02-topologies-and-configuration.md) unchanged).

## 7. Mesh decisions recorded here (⚑O25–O30, ⚑T13)

Confirmed by the user 2026-10-07. These were proposed in chat during the time session (2026-10-05) and never written down
elsewhere; they are stated here in full and analysed in §1–§6 above. The ids are YFex.Offline's (⚑O25–O30) and YFex.Time's
(⚑T13); ⚑T13's row is in [time decisions](../time/decisions.md), ⚑O25–O30 have no row of their own yet (offline README
lists them as one range pointing here).

| ⚑ | State | Question | Recommendation | Alternative (cost) | Lands in |
|---|---|---|---|---|---|
| ⚑O25 | decided 2026-10-07 | Who runs a peer endpoint? | **Any enrolled installation of a site may** run a small mTLS peer endpoint. Always on for `SiteBroker`; **opt-in per site** for terminals through the roster (`BrokerOnly` or `AllInstallations`), because it needs an inbound firewall rule on every checkout. Default `BrokerOnly`; the installer adds the rule when the site turns the mesh on | every installation always listens (firewall prompts on every checkout); only the broker (Direct sites without a broker lose time/relay/bundle sharing) | Installations |
| ⚑O26 | decided 2026-10-07 | What may travel through any friend? | Only **signed or idempotent** traffic: time (NTP-style stratum), **relay to central** of signed envelopes, receipts, log and audit batches, **central-signed bundles gossiped** with version floors, offline **facts** as append-only signed envelopes, **signed store decisions** (site approvals, price overrides). A relaying friend can drop or delay, never forge or alter | anything (an unsigned answer from a peer becomes a decision) | Installations (transport), Offline/Logging/Audit (meaning) |
| ⚑O27 | decided 2026-10-07 | Scarce resources (budgets, agreement credit, stock reservations, unique claims)? | **Never gossiped.** Pre-partitioned slices (⚑O14) + an **optional coordinator** chosen by the roster (the broker, or a named terminal), **no automatic election** (⚑O2). Exclusive claims need the coordinator; without it, **accept and flag** at reconciliation | peer consensus (a consensus protocol in a pharmacy, failure modes worse than the outage) | Offline |
| ⚑O28 | decided 2026-10-07 | Share query caches between terminals? | **Never.** Unsigned `ICacheable` results are one terminal's view; a peer could serve anything. Data other terminals must see travels as signed bundles or signed facts | share caches (a compromised terminal poisons every checkout's prices) | Offline (no channel offered in Installations) |
| ⚑O29 | decided 2026-10-07 | How wide does each channel share? | **Per channel, by tenancy level, in the signed roster.** Defaults: time and relay **tenant-wide** (any friend of the tenant may relay my signed batch to central), bundles and facts **site-wide**, personal data **minimal** (sealed to central with `RecipientSealing`, never readable by peers). A visitor (regional laptop) gets only tenant-wide channels unless the site roster lists it for more | one level for everything (either over-shares facts or under-uses relays) | Installations (enforcement), roster (data) |
| ⚑O30 | decided 2026-10-07 | Discovery and trust? | Discovery **automatic** (manifest addresses → signed `yfex.installation` beacons → typed address); trust and tenancy **only from certificates + roster**. The hardware fingerprint is only a hint ("looks like the old CAIXA-02") | manual IPs only (DHCP breaks stores); trust from subnet/SSID | Installations + Networking |
| ⚑T13 | decided 2026-10-07 | May a peer anchor time? | **Yes, like NTP:** a friendly peer that is itself anchored (not `Unanchored`, stratum < 16) is an **unauthenticated** candidate (`Authenticated = false` even over mTLS). Central and the broker always win. Peers **vote together with NTP** (Marzullo); "strictly after NTP" needs a small per-kind priority in YFex.Time, which is a sub-option. Peer-raised `RollbackDetected` ([time 03 §4](../time/03-site-time.md)) is not built yet (§2.3). It **never** makes the clock usable for security decisions and never pulls time back (T3/T10/T11 unchanged). Amends T12 "peers are evidence only" | peers as evidence only (a terminal alone on a LAN without internet has no estimate at all) | YFex.Time (rule) + Installations (`UsePeerTime`) |
