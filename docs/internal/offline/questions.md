# YFex.Offline — Questions

## O-Q1 · 2026-12-04 · ⚑O4

Question: LAN trust?
Options:
1. (recommended) tenant private CA at central, installation certificates with URN SANs, mutual TLS 1.3 pinned to the tenant root; to central public TLS + signed installation assertion (mechanism built by YFex.Installations, ⚑I6, ⚑I7, ⚑I11)
2. PSK (one stolen terminal exposes all)
3. trust on first use
4. plain TLS + bearer tokens
5. AD CS (most pharmacies have no domain)
Read: 13 §4, 03 §3, 03 §4
Answer:

## O-Q2 · 2026-12-04 · ⚑O5

Question: Installation keys?
Options:
1. (recommended) two ECDsa P-256 keys per installation (transport, evidence), CNG non-exportable, TPM first; one identity for approvals, audit, logging, privacy (fixes F11); stores in YFex.Installations (⚑I4, ⚑I15)
2. one key for everything (lifetimes clash)
3. per-library keys (three enrollments per terminal)
Read: 13 §5, 03 §2
Answer:

## O-Q3 · 2026-12-04 · ⚑O6

Question: Discovery?
Options:
1. (recommended) manifest addresses → signed UDP beacon → typed address; discovery never implies trust; mechanics in YFex.Networking, beacon kind `yfex.installation` owned by Installations (⚑I12)
2. manual IP only (DHCP changes break stores)
3. full mDNS (more code, same trust result)
Read: 13 §6, 04 §2
Answer:

## O-Q4 · 2026-12-04 · ⚑O7

Question: Pairing while central is unreachable?
Options:
1. (recommended) allowed via SAS code comparison + manager permission; provisional certificate ≤ 72 h from a short-lived site issuing CA held by the broker; disabled by default, enabled per site (mechanism: Installations ⚑I14, I5)
2. never (a dead terminal waits for the internet)
3. always on (more attack surface)
Read: 13 §7, 03 §6
Unblocks: needed by O-P5
Answer:

## O-Q5 · 2026-12-04 · ⚑O8

Question: Format for offline data from central?
Options:
1. (recommended) one `SignedBundle` (ECDsa P-256 over canonical header + payload hash), per-stream monotonic versions, audience, validity, version floors, app-extensible `BundleKind`; format and verifier in YFex.Installations (⚑I9), Offline keeps its kinds
2. per-feature formats
Read: 13 §8, 05 §2
Answer:

## O-Q6 · 2026-12-04 · ⚑O10

Question: Device time?
Options:
1. (recommended) `TrustedTimeProvider : TimeProvider`: max(wall + anchor offset, high-water + monotonic); rollback detected and flagged; anchors from central and broker; implemented by YFex.Time (⚑T1–T12)
2. trust the wall clock (expiry and order become editable)
Read: 13 §10, 05 §4
Answer:

## O-Q7 · 2026-12-04 · ⚑O33

Question: A local model for site terminals?
Options:
1. (recommended) later: terminals and handhelds run rules only; the site broker's host may serve a local YFex.Inference model over a peer channel for suggestions
2. ship model files to every terminal (size, RAM, updates)
Read: 13 §28, ← ⚑IF18 ([inference](../inference/README.md))
Answer:

## O-Q8 · 2026-12-04

Question: ⚑O4, ⚑O5, ⚑O6, ⚑O8 and ⚑O10 were built by YFex.Installations and YFex.Time, but the old design never recorded your confirmation of the Offline rows, so the migration kept them open. Confirm them as built?
Options:
1. (recommended) yes: mark all five decided (ydoc ok)
2. no: keep them open and review each
Read: decisions.md; 13 §4–§10
Answer:

## O-Q9 · 2026-12-04

Question: Does the fiscal module (YFex.NFe) own contingency emission and its deadlines, consuming only YFex.Offline's mode, lanes and trusted clock (open question of the old README, 12 §5)?
Options:
1. (recommended) yes, the fiscal module owns it
2. no, YFex.Offline must provide contingency support
Read: 12 §5
Answer:
