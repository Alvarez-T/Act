# 13 — Decision notes

The full text of decisions whose row would pass the 600-character limit of `decisions.md`. Each section holds the
decision as it was recorded; the row keeps a one-line summary and points here.

## 1. ⚑I2 — Core types

`InstallationId` (Guid v7; `ICanonicalValue` 16 bytes; `ILogValue`; not personal data by itself, like
`ActorIdentity.Subject`), closed **enum** `InstallationRole {Central, SiteBroker, Terminal}`, **union**
`InstallationStatus(InstallationNotEnrolled, InstallationEnrolled(certificate validity), InstallationProvisional(paired by,
expires at), InstallationRevoked(at, by))` (user 2026-10-07: union only where cases carry data or behaviour, 02 §4.1),
`InstallationIdentity(Id, Role, Scope, DisplayName, Status)` with **scope as canonical text** (core cannot reference
YFex.Tenancy), ambient `LocalInstallation`.

## 2. ⚑I21 — How the code is split across operating systems

**Core: no OS code at all. Main package: everything the BCL gives on Windows/Linux/macOS** (TLS, certificates, files with
Unix modes, per-OS directories, software key fallback, Linux/macOS hint reads behind `OperatingSystem.Is…`).
**`.Windows` / `.MacOS` / `.Linux`** only for hardware keys and OS service integration. `UsePlatformKeyStore()` picks the
best registered store and records `KeyProtection`; YFex.Cryptography is asked for a `FileSigningKeyStore` and an Apple key
store (09 §5).

## 3. ⚑I24 — Where the beacon site-tag key comes from

Question: central names it (`InstallationRoster.SiteTagKey`, a key id) but never delivered key material.

Decided 2026-10-28 (user): keep as built. **As built in I3:** derived per tenant from the tenant key every installation
already receives at enrollment (the hint key, 04 §7) with its own label `installations/site-tag`
(`InstallationSiteTag.DeriveKey`). Members and visitors of the tenant recompute any store's tag; passers-by cannot. No
protocol change. Without a hint key, beacons are untagged and verifiers skip the tag (the signature still decides).

## 4. ⚑I25 — Keys of listening installations on Windows

Question: Windows: a **TPM** transport key cannot be a TLS **server** credential in user scope (09 §4 R6, measured). Which
keys do listening installations use, and what does `HardwareKeyEnrollmentPolicy` require of brokers?

Decided 2026-10-19 (user): **option 2, a software transport key for listeners**, built the same day:
`InstallationKeyStore(evidenceStore, transportStore)`, `WindowsInstallationKeys.Create(…, softwareTransport)`,
`UseWindowsKeyStore(transport: TransportKeyPlacement.Automatic)` (software for `SiteBroker`, give `Software` to terminals of
full-mesh sites), central `RequireHardwareEvidenceKeys(InstallationRole.SiteBroker)`; verified on the dev PC (broker
evidence key in the TPM, software transport key, TLS 1.3 server). The machine-scope measurement stays optional.

*Original options:* 1) Run `Machine_scope_TPM_key_as_TLS_server_measurement` (Windows.Tests) once **elevated** to measure
machine-scope TPM keys (brokers as services). 2) If machine scope also fails: listening installations keep the
**evidence** key in the TPM and use a non-exportable **software KSP transport** key (the macOS recommendation of ⚑I22/R2
applied to Windows listeners); `InstallationKeyStore` takes two stores; the broker policy requires hardware for the
**evidence** key only.

## 5. ⚑I33 — Which installation may sponsor which scope

**Options, default unchanged** (user: "ok, but create options"). `CentralInstallationOptions.MaySponsor` takes a
`SponsorRules` value: `SameScope` (**default**: own scope only, the regional laptop never sponsors a store),
`SameSite(siteRank)` (the sponsor's rung of that rank and everything under it: a checkout of the store sponsors
`…/2=deposito`; a sponsor without that rank sponsors nothing), `SameScopeOrBelow` (everything below the sponsor; unsafe
when a sponsor sits above sites), or any custom function. Built 2026-10-28.

## 6. ⚑I34 — Attestation check (reminder for later)

Deferred, decided 2026-10-28. Today chains are only recorded, so "hardware key" is a *claim*: anyone with a rooted device or
an emulator can forge a chain. A real check means: verify the chain up to **Google's hardware attestation roots**, check
Google's **revocation list** for leaked factory keys, match the challenge, then read security level (TEE/StrongBox) and boot
state, and let `IEnrollmentPolicy` require it per application. Not built because the root list and revocation list need
upkeep and emulators cannot test it (their chains are software-rooted). **Do it:** after the real-handheld run, as an
**opt-in central-only policy** (central can fetch the revocation list); or earlier if a customer or regulator requires
hardware-backed devices. **Until then** the admin UI must say "not verified", never "hardware: yes".

## 7. ⚑I36 — Enrollment without a QR and without an administrator's code

Example: an app whose users sign in with Google.

**Yes, configurable (user 2026-10-28), off by default; not built.** The QR is already optional: it is one way to deliver a
code (handhelds); the typed code from central is another, and an app can also stay `NotEnrolled` (user tokens only, like
browsers). Missing: a **user-authorized** enrollment where a signed-in person holding `installations.enroll` for a scope
enrolls *this* device in one step (the host creates the code for the person's own scope and the device redeems it at
once). Rules to keep: the scope comes from the person's permission, never from the device or the network; the user's
sign-in proves the person, not the device.

## 8. ⚑I37 — Scheduled rotation of central's issuing CA

An I5 open item. **Yes, as an option** (user 2026-10-28): an option for the CA lifetime and how early the next CA is minted,
a method central calls to rotate when due, and a ready-made **YFex.Jobs** scheduled job for hosts that use Jobs (in an
adapter package, so `.Central` does not depend on Jobs; Jobs itself is unchanged, ⚑I18). The manual rotation stays. Fits
⚑H1 (the [hosting](../hosting/README.md) design's rule for hosted services): `.Central` ships the hosted service through its
`Add…` (no Jobs dependency) and an optional `YFex.Installations.Central.Jobs` package adds a `[Job]` class; central runs it
in its own ASP.NET Core process (with Jobs when the host adds it), not as a separate executable. **Root key (decided
2026-10-28, the recommendation):** central holds only the root *certificate*, so the host may supply a signer for the root
key (online root in an HSM/TPM) and rotation is automatic; without one the job only creates the next issuing key and warns
the operator ahead of time to sign it with the offline root. **Not built.**

## 9. ⚑I38 — Restart when the receipt and the stored roster/revocations have expired

An I5 open item. **Start with the expired lists marked stale** (user 2026-10-28): peers start but the installation only
pulls fresh bundles (they verify by central's signature) and treats nobody as a trusted friend until a valid roster and
revocation list are applied. **Built 2026-10-28:** `InstallationTrustSource(…, allowStale)` / `FromProvisioning` /
`RestoreAsync(…, allowStale: true)` (DI and harness pass it); `IsStale`, `InstallationTrust.Stale`, refusal `TrustStale`;
only expiry is forgiven (signature, key and audience still verify).

## 10. ⚑I42 — Revocation while the store is offline

Question context: 11 §7 row 3; I6b step 1 found nothing built.

**A, built 2026-10-29 (user decisions the same day: evidence key, new channel, approver seam).** Bundle kind
`installations.site-revocations` (stream = the broker id, audience = the site scope, no expiry, payload = an
`InstallationRevocations` of `SiteBroker` entries), signed by the broker's **evidence key** in domain
`yfex.installation.site-revocations.v1` (`SiteRevocations.Sign`/`Verify`). Members accept it only from a `SiteBroker` member
of their roster while the roster shares channel `installations.site-revocation` (central's `RosterSettings.Default` does),
only adding (`BundleCheck.NotAdditive`); its entries count only for non-broker members of the site
(`InstallationTrust.Revocations` = tenant + site entries; `TenantRevocations`, `SiteRevocations`). Terminals ask with
`SiteRevocationClient` (`peers.RequestSiteRevocations()`); the broker's `SiteRevocationHost`
(`peers.AcceptSiteRevocations(approver)`) asks the app's `ISiteRevocationApprover` (opaque proof: by default the person's
credentials re-verified at the broker, like Site approvals), signs, applies, gossips (beacon v2 carries the version only
once a list exists) and relays it to central until acknowledged; central's `AcceptSiteRevocations()` adopts the entries with
`By = SiteBroker` at the broker's time (`AdoptSiteRevocationsAsync`). Log: log 2026-10-29 I-P6b.

Rejected: B: the broker co-signs the tenant `installations.revocations` stream (two signers on one floor; a broker list that
drops entries would widen trust). C: no offline revocation (the rest of the site keeps trusting the device until central
answers).

## 11. ⚑I43 — Self-revocation through a friend: central's push can overtake the relay's answer

**A (user 2026-10-29), built the same day:** `PeerConnection.DrainAndCloseAsync` — a friend the new trust refuses is no
longer trusted at once (no new requests, channels or pushes, `ChannelNotShared`; this side's requests to it fail) but the
requests it already sent finish and are answered before the close (at most `RequestTimeout`), so the handheld hears
"revoked" and wipes.

Before: the device wipes only after central's acknowledgement (held by a friend or unreachable → nothing wiped, the app is
told and may retry). But when the new list reaches the broker before its answer, the broker closes the device's connection
first: the device is revoked at central and on the site, never hears it, keeps its state, and no friend accepts it any more
(harness test). Chosen: **A** — `InstallationFriends` lets in-flight requests finish before it closes a peer the new list
refuses.

Rejected: B: central publishes a self-revocation only after answering (ordering, not a guarantee). C: wipe as soon as a
friend took the request (a lost request leaves the id active at central; its keys are gone, so only the seat and roster are
wrong).

## 12. ⚑I44 — May a site terminal revoke any role of its site through central

**Never the broker by default (user 2026-10-29, the recommendation), built the same day.** Default `MayRevokeFromSite` =
same scope **and** target not `SiteBroker` (the broker serves the whole site; an administrator revokes it at central);
refusal renamed `OutsideSite` → `NotAllowed` (`not-allowed`). Previously built as "any role in the same scope".
`CentralInstallationOptions.MayRevokeFromSite(caller, target)` can add a role check (e.g. never the `SiteBroker`), or widen
to the site's sub-scopes with `SponsorRules.SameSite`.
