# YFex.Installations — Log

Older entries of phases that reached `pushed`: [log-archive.md](log-archive.md).

## 2026-12-04 · docs · built

- Built: converted to the yfex-doc-format layout. The old README became README (Status, Now, Goal, Files, Phases,
  Ecosystem fit, Requests), decisions.md (⚑I1–I59, one table, ⚑I36/⚑I37 put in numeric order; ✅ and ⏸ became State
  cells), 12-why-model-packages.md (old README sections 1–5, the ⚑I4 storage table and the open questions) and
  13-decision-notes.md (full text of twelve rows over 600 characters); the site-mesh table (⚑O25–O30, ⚑T13) moved to
  06 §7; the old status paragraph is the 2026-10-05 entry. The implementation log of 08 became this file and
  log-archive.md (old headings kept as each entry's Built line); 08 keeps rules, dependencies, phases (numbered 3.1–3.7)
  and docs to update. Phases renamed I0–I6 → I-P0–I-P6 (was Phase I0 … Phase I6); I6 split into I-P6a, I-P6b (its two
  built parts) and I-P6c (the real-handheld run it still needs); the durable registry (2026-11-27) is I-P2b. The incoming
  request R-AN32 (08 §2.1) got decision row ⚑I60.
- Deviations: ⚑O25–O30 are offline-prefix ids with no row in their owner design; they stay as a table in 06 §7 and a
  question asks where their rows go. ⚑T13 is defined in the time design; its text stays in 06 §7. The stray tool markup
  at the end of 06 (`</content>`, `</invoke>`) was removed. Section references were re-pointed (old README sections → 12,
  decisions.md or 06 §7; 08 §5 → log entries); cross-design references written as text became links.
- Next: I-P6c

## 2026-12-04 · I-P6b · pushed

- Built: found on the remote while converting the design
- Commits: YFex.Installations 8ed2006, YFex.Installations 000f966, YFex.Installations 55f725f, YFex.Installations 1e2a18b
- Branch: installations/i5-i6a
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked (HEAD of the branch equals origin/installations/i5-i6a, not merged into main)

## 2026-12-04 · I-P6a · pushed

- Built: found on the remote while converting the design
- Commits: YFex.Installations 27b143b, YFex.Installations 28aa825
- Branch: installations/i5-i6a
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked (HEAD of the branch equals origin/installations/i5-i6a, not merged into main)

## 2026-12-04 · I-P5 · pushed

- Built: found on the remote while converting the design
- Commits: YFex.Installations 27b143b
- Branch: installations/i5-i6a
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked (HEAD of the branch equals origin/installations/i5-i6a, not merged into main)

## 2026-12-04 · I-P4 · pushed

- Built: found on the remote while converting the design
- Commits: YFex.Installations c25846a
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked (in origin/main)

## 2026-12-04 · I-P3 · pushed

- Built: found on the remote while converting the design
- Commits: YFex.Installations e1a8517
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked (in origin/main)

## 2026-12-04 · I-P2b · pushed

- Built: found on the remote while converting the design
- Commits: YFex.Installations 355b335
- Branch: installations/i5-i6a
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked (HEAD of the branch equals origin/installations/i5-i6a, not merged into main)

## 2026-12-04 · I-P2 · pushed

- Built: found on the remote while converting the design
- Commits: YFex.Installations e1a8517
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked (in origin/main)

## 2026-12-04 · I-P1 · pushed

- Built: found on the remote while converting the design
- Commits: YFex.Installations 43891a8
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked (in origin/main)

## 2026-12-04 · I-P0 · pushed

- Built: found on the remote while converting the design
- Commits: YFex 9d3ceeb
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked (in origin/main)

## 2026-10-27 · docs · built

- Built: Docs synced with the crypto deliveries (docs only, no code)

### Detail

YFex.Cryptography built two things this library waited for ([crypto 12 §5](../cryptography/12-phases-and-acceptance.md), 14 §9–§10):
- **Key-agreement key store** `IRecipientKeyStore`: `CngRecipientKeyStore` (`.Windows`, TPM first, measured ≈ 47 ms per agreement) and
  `SealedRecipientKeyStore` (files, every OS). **The I5 key-agreement item is no longer blocked.**
- **`YFex.Cryptography.Android`**: R7 answered on emulators (Keystore key = TLS 1.3 client credential), so handhelds keep both keys in the
  Keystore. The real-handheld run is still pending.

Updated: README status + ⚑I4; 04 §1 (Android row, key-agreement stores, the closed Linux/macOS gap); 08 §2 (dependency rows), §3 I5 and
I6 (I6 split into **I6a**, not blocked: Android package, attestation at enrollment, lost-key handling, online QR path; and **I6b**, after
I5); 09 §2 (state under `NoBackupFilesDir`, not `FilesDir`; key-agreement row; key-store gap closed), §5 status; 11 status, §1, §6, §9.
Found while checking the code for I6a: `InstallationStorageOptions` has no Android default; `IInstallationKeyStore` and the enrollment
request have no attestation challenge or chain; `AndroidKeystoreKeyLostException` would escape from `InstallationStateStore`'s ring load.
Backup: `C:\Temp\installations-backup\docs-sync-2026-10-27\`.

**Next:** I5 (SAS pairing, site issuing CA, provisional certificates + central confirmation, key-agreement key, rotation drills, chaos
suite); I6a can run alongside it; one real-handheld run of the crypto device tests settles StrongBox.

## 2026-10-15 · docs · built

- Built: Note from the Offline session (docs only, not an Installations phase)

### Detail

The user confirmed Offline ⚑O2: the site coordinator is chosen **automatically by central while online** and saved in the roster
(`RosterEntryStatus.Active` for one `SiteBroker` installation, `Standby` for the other eligible PCs, which run a dormant broker); an admin
may pin one; nothing changes during an outage ([offline 02 §4.1](../offline/02-topologies-and-configuration.md)). Note added to 06 §4. Asks of this library, needed by Offline Phase 4:
terminals report friend reachability to central; firewall-rule presence in diagnostics (already an I5 item); ⚑I25 solved for any
installation that may become `Active` (or software keys allowed for that role). No code changed.

## 2026-10-05 · docs · built

- Built: design written (state DESIGN, 2026-10-05); the old README status paragraph follows unchanged, it was the
  running summary of the design until the conversion of 2026-12-04

### Detail

**Status:** DESIGN (2026-10-05). **2026-10-07: the user confirmed ⚑I1–I3 and ⚑I5–I20** (I2 with the evaluation "union only where
needed" → `InstallationStatus` is a union, `InstallationRole` stays an enum, 02 §4.1). **⚑I4 confirmed 2026-10-07** after the storage
explanation (§6.1). **Platforms (user, 2026-10-07):** core and library must work on Windows, Linux and macOS with each OS's
restrictions → [09](09-platforms.md), ⚑I21–I22. **Licensing** is out of scope with two hooks → [10](10-licensing-boundary.md), ⚑I23. **The installer tool is deferred** to a
future **YFex.Installer** library, after everything else is done (no `.Tool` package here).
**Implementation started 2026-10-07:** I21–I23 approved as recommended (user wrote “L21 to L23”). **Phase I0 complete:**
core contracts, 25 new tests and Windows NativeAOT smoke. **Phase I1 complete (Claude took over from Codex on 2026-10-07; review findings and deviations in 08 §5):** keys, certificate profile, signed bundles with publishers and floors, roster, revocations, trust; 46 tests; NativeAOT 0 warnings. **I2 done 2026-10-08, reworked 2026-10-13. I3 done 2026-10-14** (peer endpoint, friends, beacons, harness; open ⚑I24–I25, §6.3). **I4 done 2026-10-14** (mesh channels time, relay, bundle gossip; central relay ingress and RPC link; ⚑T13 in YFex.Time). Runtime phase I5 remains; see [08 §5](08-phases-and-acceptance.md). **2026-10-20:** Android handhelds designed
([11](11-mobile-handhelds.md), ⚑I26–I32 confirmed, Phase I6 after I5). **2026-10-27:** YFex.Cryptography built the key-agreement
key store (I5 is no longer blocked) and `YFex.Cryptography.Android` (Keystore keys work as TLS client credentials on emulators); see
08 §2. **I5 pairing + key agreement built 2026-10-27** (SAS with commit/reveal, site issuing CA, provisional + central confirmation; 08 §5).
**I6b:** revocation from the site (2026-10-28), offline site revocation ⚑I42, **presence ⚑I30** (2026-10-29) and the **broker path and
sponsor push** (2026-10-31) built; I6 acceptance still needs the real-handheld run (08 §5 "I6b step 2" also lists an open point on sponsor
terminals as witnesses). **2026-10-31:** first run on two real machines (development PC and a Raspberry Pi 3, 32-bit Linux), 08 §5.
**2026-11-27: durable central registry built** (⚑I46–I59, §6.7): `YFex.Installations.Central.Data` (`SqlInstallationRegistry`, schema
module `yfex.installations`) over YFex.Data, one rules engine `InstallationRegistry` shared with the in-memory registry; this unblocks
Licensing LC-P3/LC-P4 (08 §5 "2026-11-27"). The
site-mesh decisions **⚑O25–O30** and **⚑T13** (§7) were confirmed by the user on 2026-10-07 and are now part of the design.
**Why now:** user decision ⚑N6 (2026-10-05, time/networking sessions): installation identity and "friends" are their own library,
not part of YFex.Offline. Networking only finds candidate machines; Installations decides who is a friend, **only from enrollment
certificates, never from the network**. This also fixes offline finding **F11** (three relays, four device identities, each with
its own pairing and trust store).
**Repo:** `C:\Dev\YFex\YFex.Installations` (sibling, like YFex.Time, YFex.Cryptography, YFex.Networking). **Core types:** namespace
`YFex.Installations` in YFex core (`YFex/src/YFex/Installations`, types only, like ⚑K2).
**No NuGet package** is added: BCL (`SslStream`, `X509Certificate2`), YFex.Cryptography for every key, signature and certificate,
YFex.Networking for discovery, YFex.Tenancy for scopes.
**Audience:** the user first, then the sessions that implement the phases ([08](08-phases-and-acceptance.md)).
**Normative vs sketch:** names in code blocks are normative unless marked `// (sketch)`.
