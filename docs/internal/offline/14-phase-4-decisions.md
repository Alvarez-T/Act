# 14 — Phase 4 decisions ⚑O34–O41 and the feed ordering

The Phase 4 decision list (old ids D1–D8, asked 2026-10-20) word for word, with the ⚑O35 refinement and the 4e sub-spec
that build on it. States and short forms are in [decisions.md](decisions.md).

## 1. ⚑O34 (was D1) — Second factor (AN-P5) and offline sign-in

- As built before the decision: offline sign-in checks only the password (terminal) or code + PIN/secret (broker)
- Options and answer: **✅ 2026-10-20: (a) + (b)** — allowed; the session carries "second factor not checked" and central raises one finding per session; a per-site setting limits those people to the offline profile. User asked for the verifier-theft check → ⚑O40

## 2. ⚑O35 (was D2) — Order of `offline.feed` entries made while the broker is off (`Mesh = AllInstallations`)

- As built before the decision: no peer-to-peer feed yet
- Options and answer: **✅ 2026-10-20: (b) the latest change wins.** Only on sites with `Mesh = AllInstallations` and only while the broker is off (otherwise the broker orders the feed): terminals send `offline.feed` entries to each other, and every terminal keeps, per feed key (e.g., product + field), the entry with the latest trusted decision time (tie: lower installation id), whatever the arrival order, so all converge. When the broker or central returns, it re-orders those entries by the same time and its result is final; each such entry carries a flag ("decided without coordinator") and central reviews them. The user accepts the residual risk — a person who manipulates the clock could make an older change win — because the case needs broker **and** central off, and trusted time (rollback detection, peers never pulling time back, `time.*` findings) already limits it

## 3. ⚑O36 (was D3) — Optional SNTP server on the broker

- As built before the decision: not built; YFex.Time has an SNTP **client** (`NetworkTimeSource`) and a W32Time monitor (`YFex.Time.Windows`), no server
- Options and answer: **✅ 2026-10-20: not built.** Trusted time already reaches terminals over the mTLS `time` channel (`UseSiteAnchor()`); an SNTP server would only align the Windows taskbar clock, is unauthenticated and opens UDP 123 on the broker. The site time table shows skewed terminals instead. Revisit only if stores ask

## 4. ⚑O37 (was D4) — **Weighted per-terminal shares**

- As built before the decision: `GrantTerminalsAsync` splits evenly only
- Options and answer: **✅ 2026-10-20: even split stays**; add weights (set by an admin, or from the last 30 days of use) only when a store has the case. Shares only matter while the broker is off (with it, terminals reserve from its pool)

## 5. ⚑O38 (was D5) — **`IFactReconciler<T>`** (08 §3 step 11): the app's hook after a Fact is applied with findings (stock check, collect an agreement balance)

- As built before the decision: designed, **not built** (only named in a doc comment of `OfflineFindings`); findings go to the review queue only
- Options and answer: **✅ 2026-10-20: build it in this phase**, optional per command (Facts are never rejected, so compensation is the app's only lever)

## 6. ⚑O39 (was D6) — **Who wins between competing Requests / unique claims** from standalone terminals

- As built before the decision: first envelope to **reach** central wins (`ClaimAsync` keeps the first holder); no global order across standalone installations; the loser's `ConflictPolicy` applies
- Options and answer: optional arbiter (e.g., `IOfflineConflictArbiter<T>`): central holds competing Requests for a short window and an app rule picks by role, lane or corrected decision time. Requests only (Facts cannot be undone). **✅ 2026-10-20: as recommended** — keep "first to arrive" by default; build the arbiter only when an app brings a real case

## 7. ⚑O40 (was D7) — **Theft of site verifiers** (user question 2026-10-20)

- As built before the decision: the account password never leaves central (peppered). The broker's `authentication.verifiers` bundle holds **unpeppered** PBKDF2 (600 000) verifiers of the **same PIN** central accepts ([authentication 04 §4](../authentication/04-passwords-pins-credentials.md)), signed but not encrypted; central keeps every published version (`SqlOfflinePublicationStore`). A terminal keeps a PBKDF2 verifier of the user's **real password** (≥ 8 chars by default), encrypted only if the app registers the encrypted store (documented, not enforced). Whoever extracts a verifier (admin on the running PC, or the store plus its root key) brute-forces a 4–6-digit PIN in seconds to minutes and can then use that PIN at central too
- Options and answer: recommended: (1) the broker and terminals **re-wrap** every verifier on receipt with a non-exportable TPM HMAC key and drop the raw copy (a copied file is useless away from that PC; guesses must run on it, under its lockout); (2) **seal** the verifier bundle to the broker (`RecipientSealing`) and keep only the newest version at central; (3) refuse to start `KeyValueOfflineCredentialStore` over an unencrypted store; (4) raise `MinimumPasswordLength` default to 10 (05 §5 and the `Secret` kind already say 10); (5) Authentication option: PIN sign-in at central only from an enrolled installation of the person's site (a cracked PIN alone is not enough). **✅ 2026-10-20: all five.** Clarified with the user: (3) does **not** stop terminals keeping verifiers — standalone sign-in still works with broker and central down; it only makes a missing storage encryption a start-up configuration error instead of a silent plain-text file. Without a TPM (Windows 10 PCs) the re-wrap key falls back to a software key under the root key (weaker, flagged in diagnostics). **Configurable (user condition, 2026-10-20):** the existing per-site `OfflineLimitKeys` (verifier validity 7 d · 1 h–30 d, cached users 20 · 1–200, minimum password 8 → **10** · 6–64, lockout failures and duration, session length) plus new ones built with ⚑O40: a per-site boolean "require a hardware (TPM) key for verifiers" (default off: software fallback + flag), how many verifier-bundle versions central keeps (default 1), and Authentication's realm option "PIN sign-in at central only from an enrolled device of the person's site". **Fixed safety floors** (not settings): a standalone terminal never verifies a PIN, and the terminal's credential store must be encrypted (tests use the in-memory store)

## 8. ⚑O41 (was D8) — **Step-up while offline** (user question: "password to sign in, PIN for operations")

- As built before the decision: online it exists (Authentication: `.RequireRecentAuthentication(maxAge, minimum)`, inline approvals, lock/unlock with PIN). Offline there is **no step-up**: a command with that requirement replayed at central gets `ReauthenticationRequired` → High finding (Fact) or rejection (Request) (`OfflineCentralRpc`)
- Options and answer: recommended: the broker (PIN) or terminal (password) re-verifies and signs a **step-up record** into the offline session (method + trusted time); envelopes cite it and central checks `maxAge` against it. Without a broker a standalone terminal accepts only the password (no PIN). **✅ 2026-10-20: as recommended.** `maxAge`/`minimum` stay the command's own (Authentication's `.RequireRecentAuthentication`); offline step-ups use the same lockout settings as offline sign-in

## 9. ⚑O35 refinement — ranking inside the trusted-time window

**⚑O35 refinement — proposed 2026-10-30; the user confirmed the recommendation ("go with your recommendation"); not built.** Build it
in 4e. Factor A waits for the site time table (4f).
- **Ordering key:** (1) trusted decision time, compared within the trusted-time uncertainty plus a configured margin (proposed default
  5 min); (2) trust rank of the source installation, used only inside that window; (3) installation id, lower wins. No factor can
  override time outside the window.
- **Who ranks:** only the coordinator, and only while the broker is live (✅ 2026-10-30: central does not rank). It signs the ranking into an
  `offline.feed.ranking` snapshot (version, factor list, one score per installation) that every terminal keeps. A terminal never ranks
  itself; it only compares the signed numbers.
- **Factors, recommended order:** (A) time health: anchored to the broker or central through the `time` channel, no `ClockRollback` in
  the last N days, closeness to the site median (the site time table). (B) installation standing: roster `Active`/`Standby`, not
  `ProvisionalInstallation`, hardware evidence key before software. (C) history: findings and rollback events in the last N days from
  installation diagnostics. Kept for later: (D) witnessed presence (⚑I30, handhelds). (E) the actor's business role is **not** a trust
  factor; it belongs in an app conflict rule (⚑O39).
- **Mechanism options:** (1) fixed rule in code: simple, but a new factor needs a protocol change. (2) **Pluggable ordered factors,
  compiled by the coordinator into the signed snapshot (recommended):** a new factor is a new factor id and score, and terminals need
  no change because they only compare numbers. (3) Weighted sum: hard to explain and has cliff effects; rejected. (4) Rules-engine
  evaluation on each terminal: rule versions diverge offline; rejected.
- **Dependencies:** the snapshot and factor B can be built now (the broker's roster and ledger exist). Factor A needs 4f.
- **✅ 2026-10-30 (user):** factor A looks back **7 days** and factor C **30 days**, and the margin is **5 minutes**. All three are
  defaults that each site can change. **Only the broker ranks:** central never signs a ranking, and with the broker off, terminals keep
  using the last ranking they hold, whether central is reachable or not. Details are in the 4e sub-spec below.

## 10. 4e sub-spec — feed ordering and the ranking snapshot

**4e sub-spec — feed ordering and the ranking snapshot (written 2026-10-30, before the build; the user accepts it with the ⚑O35 refinement)**

*Scope now:* the ordering key, the signed `offline.feed.ranking` snapshot (codec, coordinator signer, terminal verifier and holder) and factor B (standing). *Not now:* factor A (needs the site time table, 4f), factor C (history, later), the terminal-to-terminal `offline.feed` entries and their push path (they need the durable broker store of 4c and the feed's own push topic), and central's review flag on entries decided without the coordinator.

*Ordering key (per feed key, e.g. product + field):* every source installation keeps only its latest entry for that key, so the set is one entry per installation. Let **L** be the entry with the latest trusted decision time (tie: lower installation id). An entry **e** *contends* when `L.time − e.time ≤ W`, where `W = margin + bound(e.uncertainty) + bound(L.uncertainty)`, and `bound(x)` is `x`, or 0 when the uncertainty is `TrustedInstant.UnknownUncertainty` (an unknown bound never widens the window, so time decides, as in ⚑O35). The winner is the contender with the highest ranking score; tie: lower installation id. The **margin** defaults to **5 minutes** (decided here: it covers the ordinary skew of peer-synced terminals, measured in minutes, without letting rank override a real later change; it is an option of the ordering, valid 0 to 24 hours, and becomes a per-site `OfflineLimitKeys` entry once 4b's limit keys are committed). Anchoring on **L** is deliberate: a pairwise "within the window" test is not transitive, so the winner would depend on arrival order; anchored on the set's latest, the winner is a function of the set alone, and every terminal converges. With no snapshot held, every score is 0 and the id decides inside the window.

*Ranking snapshot (`offline.feed.ranking`):* signed by the coordinator with its evidence key (domain `yfex.offline.feed-ranking.v1`), content = coordinator · **version** (≥ 1; a terminal keeps only a strictly newer version, from any coordinator) · signed-at (trusted instant) · **factor list** (1 to 8 factor ids, most significant first) · **one score per installation** (a `ulong`, sorted by installation id, no duplicates). Byte *i* of a score is the value of factor *i* (0–255, most significant byte first), so a terminal compares the numbers and never interprets them. Factor ids: **1 standing (B)**, 2 time health (A, 4f), 3 history (C, later); an unknown id is kept and compared, not interpreted. Standing (B) = roster status (Active 2, Standby 1, anything else 0) × 4 + (not `Friend.Provisional` ? 2 : 0) + (hardware evidence key ? 1 : 0): the three tests in the order the refinement lists them. A hardware evidence key is not carried by the roster today (only central's enrollment policy knows the protection), so the caller supplies it; carrying it to the coordinator is an open item for Installations. Wire v1 (strict, golden-pinned): content = `tag 1 · coordinator · version · bytes(trusted instant) · factor count · factor ids · score count · (installation · score)*`; the signed form = `tag 1 · bytes(content) · signature`, like the delivery receipt. A terminal verifies against the coordinator's key record and checks that the signer is the coordinator it knows as the roster's `Active` broker. **Only the broker ranks (✅ 2026-10-30):** central never signs a ranking. With the broker off, terminals keep the last ranking they hold, and it orders their feed entries until a live broker sends a newer one.

*Per-site settings (✅ 2026-10-30, defaults the user accepted, each changeable per site; they become `OfflineLimitKeys` entries once 4b is committed):* the ordering margin, 5 min (0–24 h); factor A's look-back for clock rollbacks, 7 days (1–30); factor C's history window, 30 days (7–180). Seven days matches the verifier validity and the certificate grace; 30 days matches ⚑O37's "last 30 days of use".

*Version continuity (✅ 2026-10-30, user confirmed the proposal; built, log §5):* versions count per broker, not per site. A terminal keeps a ranking from the roster's current `Active` broker if it is newer than the last one it holds **from that same broker**, or if the ranking it holds came from another broker. The roster already says the broker changed, and the old broker's rankings are refused because it is no longer `Active`. The broker sets the version from its trusted signing time in milliseconds, at least its last version + 1, so a restart needs no durable counter and this does not wait for 4c. A broker clock set back only delays its next ranking (`NotNewer`) until time passes the last version.

*Hardware evidence key (✅ 2026-10-30, user chose (a); Installations' change, not built yet):* factor B gives +1 to installations whose evidence key is hardware-protected, but the broker that ranks cannot see this: a roster entry carries the public key, not its protection; only central's enrollment knows. The options are (a) Installations adds the evidence-key protection to each signed roster entry (an additive field central fills from enrollment; recommended), or (b) drop the hardware test from factor B and keep only the roster status and the provisional test. Until then the caller supplies it.
