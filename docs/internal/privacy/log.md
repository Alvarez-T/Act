# YFex.Privacy — Log

## 2026-12-04 · docs · built

- Built: converted to the yfex-doc-format layout. The old README's status notes, "Why this exists", mental model, projects and
  hard constraints moved to 14; its decision table became decisions.md; the "Implementation log" of 11 became this file.
  Phases renamed: Phase 0–7 → P-P0–P-P7, and the phases Tier 1 built in part were split: P-P0a/P-P0b (was Phase 0),
  P-P1a/P-P1b (was Phase 1), P-P2a/P-P2b (was Phase 2); the `a` rows are the Tier 1 parts, the `b` rows the rest. The
  decision ids of each old phase heading became its Needs. Unnumbered H2 headings numbered (12) or turned into bold labels (09
  "What the developer decides", 13 "Index"); law paragraphs written `art. 14, § 1` so they no longer read as section refs;
  references to the logging design's sections written out in words.
- Decisions: taken ⚑P3, ⚑P4, ⚑P7, ⚑P24 (applied in Tier 1 with no recorded user OK: P3's 7 values, P4's `DataCategory`, P7's
  mask patterns and presets, P24's `RecordLevel`); changed ⚑P18 (the user's 2026-11-05 decisions: the scrubber lives in
  Privacy, value objects find themselves through the core `IExtractable<TSelf>`). The other rows stay `open`: no answer
  recorded.
- Deviations: phase states are `built` with the dates of the old log. YFex core (9d3ceeb) and YFex.Privacy (8e74475, 39a4530,
  2cba23c, 3c95495) hold the Tier 1 commits and are on their upstream, but the old log recorded no hashes for the other repos
  (YFex.Domain, YFex.Logging, YFex.Web, YFex.Profiling; YFex.Automation was not under git), so `committed`/`pushed` were not
  claimed. Ecosystem fit rows written from the libraries the old text names.
- Next: P-P2b (`Pseudonymizer`), once ⚑P11–P14 are answered

## 2026-12-03 · docs · built

- Built: next step checked against git. Phase 2 `Pseudonymizer` (Profiling hashing, logging's `Hash` mode, and removing
  `TransportSaltKey`) is still not built: YFex.Privacy's later commits are the erasure log PR1 (2026-11-12, databases-and-backups
  ⚑DB21, privacy 07 §8) and phone scrubbing through core `PhoneNumber` (2026-11-19).
- Commits: YFex.Privacy 4d41610 (erasure log PR1), YFex.Privacy d3cc90e (phones through core `PhoneNumber`, domain `Telefone`
  removed)
- Decisions: user rule (2026-11-05): the UI mask presenter is last. Do nothing on it until the user asks. The older "Next"
  lines that list the presenter are history.
- Next: P-P2b

## 2026-11-18 · docs · built

- Built: ⚑P26–P29 added with the [YFex.Inference proposal](../inference/README.md) (⚑IF3, ⚑IF4, ⚑IF41, ⚑IF6), all pending.

## 2026-11-05 · P-P2a · built

- Built: (was Tier 1 remainder, part 5 — Profiling `PrivacyScrubber` → `PropertyRedactor`.)
  YFex.Privacy: `NameConventions` (02 §5.2 at run time: whole-token matching on camelCase/PascalCase/`_`/digits, lower-case,
  Portuguese diacritics folded, built-in Portuguese + English table incl. compounds such as `full name`, `e mail`, `nome` + person
  token; `CreateBuilder().Add(...)/.AddCombination(...)` for app tokens; span lookups, no allocation) and `PropertyRedactor` (06 §6:
  in place through the dictionary's value slots; sensitive/financial/secret names → `<redacted>`, personal names →
  `PersonalValueRedaction` callback or the level's mask, other text → `TextScrubber`).
  YFex.Profiling: `TelemetryPrivacy` (default conventions + telemetry keys `title`, `url`, `uri`, `mac`, `machine`/`user`/`host`/
  `computer`/`device` + `name`; personal values → host hash for URLs, IP mask, salted hash otherwise; scrubber
  `TelemetryOptions.Scrubber`, default All + `LongDigitRuns` as labels). `TelemetryBatch` redacts in place before shipping or
  queueing (no LINQ, one snapshot array per batch; queued events are never redacted twice). `PrivacyScrubber.Scrub` is an
  `[Obsolete]` shim returning a redacted copy; `MaskIpAddress` uses core `Masks`; `HashUrl` without a bare `catch`.
  **Behaviour changes (intended):** `multipleMonitors`, `shipping`, `recipient` stay readable (substring bug); `userName`,
  `machineName`, `zipCode` are now hashed; secret names erased; free-text values scrubbed (e-mails, URL queries, IPs, digit runs);
  IP masks end in `.*` / `:*` (were `.xxx` / `:xxxx`); non-IP → `******` (was `masked`).
  **Tier 1 status:** done except the UI mask presenter (last, by decision). Next non-UI step is Phase 2's `Pseudonymizer` (its
  trigger is now real: Profiling hashing, and logging's `Hash` redaction mode).
- Commits: YFex.Privacy 3c95495 (found in git during migration)
- Decisions: user decision: the UI mask presenter stays last and is not started; continue with the next non-UI step.
- Deviations: `HashString` is still SHA-256(value + salt), not a keyed pseudonym: replacing it changes every hashed value the
  telemetry server joins on, so it moves with Phase 2 (`Pseudonymizer`, key from the vault) together with removing
  `TransportSaltKey`.
- Tests: YFex.Privacy.Tests 92 (+37), YFex.Profiling.Tests 68 (+2; 6 expectations updated to the changes above). Privacy AOT
  smoke +4 redaction checks, 0 IL warnings, exit 0.
- Next: P-P2b (`Pseudonymizer`)

## 2026-11-05 · P-P2a · built

- Built: (was Tier 1 remainder, part 4 — `IExtractable<TSelf>`: value objects find themselves in text.)
  YFex core `Values/IExtractable.cs`: `static abstract bool TryExtract(ReadOnlySpan<char> text, out TSelf value, out int start,
  out int length)`. Types only.
  YFex.Domain: `Cpf.TryExtract` (hand-written span scan, no regex: `11144477735`, `111.444.777-35`, `111444777-35`, check digits,
  not glued to digits/letters or to a number separator followed by a digit), `Telefone.TryExtract` (generated regex, DDD required;
  unformatted only as an 11-digit mobile or with 55; country code dropped). No allocation without a match (Telefone allocates its
  digit string on a match).
  YFex.Privacy: `ExtractableDetector<T>` (`T : IExtractable<T>, IClassifiedData<T>`; label = type name in lower case; masks with the
  type's own `TryWriteMasked`, so `***.444.777-**` like a typed Cpf), `TextScrubberBuilder.Add<T>(label, prefilter)`,
  `ITextDetector.TryWriteMask` default member (custom detectors may supply their own mask).
  YFex.Logging: `RedactionBuilder.Detect<T>(label, prefilter = LongDigitRun)`.
- Commits: YFex.Privacy 2cba23c (found in git during migration)
- Decisions: user decisions: finding a value in text is a core contract shared by Privacy, Profiling, scraping and Search (not a
  member of `IClassifiedData<T>`); name `IExtractable<TSelf>`, spans only (one interface; a UTF-8 sibling only when a consumer
  needs it), the method returns the parsed value and its position (06 §4); changed ⚑P18.
- Deviations: the plan said "logging drops `LongDigitRuns` by default". Logging is domain-agnostic and cannot register `Cpf`
  itself, so the default stays fail-closed; an app that registers its documents drops the fallback:
  `.Redaction(r => r.Detect<Cpf>().Detect<Telefone>().BuiltInDetectors(BuiltInDetectors.All))`.
- Gotchas: allocation gates were flaky: tier-0/OSR code of the scan loops allocates for several rounds while tiering up. Both
  gates (Entity.Public, Privacy) now measure in a helper method and repeat until a round allocates 0 B (max 20 rounds); a real
  allocation never settles.
- Tests: YFex.Tests 234, YFex.Entity.Public.Tests 35 (+29), YFex.Privacy.Tests 55 (+14), YFex.Privacy.Generator.Tests 18,
  YFex.Logging.Tests 66 (+1), YFex.Logging.Generator.Tests 16. AOT: Privacy smoke (+3 extraction checks) and Logging smoke, 0 IL
  warnings, exit 0. `yfex.slnx` does not restore (pre-existing: it lists the missing `YFex.System.Tests.csproj`).
- Next: Profiling `PrivacyScrubber` → `TextScrubber` (+ `Add<Cpf>()`); UI mask presenter. Later implementers of
  `IExtractable`: `Rg`, `Cnpj` (public, not registered for redaction), EAN, NCM, NF-e key for Search and scraping.

## 2026-11-05 · P-P2a · built

- Built: (was Tier 1 remainder, part 3 — PortableSecretStore / LinuxSecretStore plain text.)
  New project `YFex.Automation.Secrets` (Abstractions + YFex.Cryptography): `SealedFileSecretStore`, the Automation
  `ISecretStore` over Cryptography's `FileSecretStore` (sealed `*.sealedsecret` files bound to the key name, owner-only on Unix).
  Environment variable first (`YFEX_<KEY>`, unchanged). Root key: `YFEX_ROOT_KEY` when set, else a 32-byte key file next to the
  directory (`<directory>.root.key`). Legacy plain-text `*.secret` files are sealed on first read and deleted; `SetAsync` deletes
  them too.
  `PortableSecretStore` (Core) and `LinuxSecretStore` (Platform.Linux) are thin wrappers over it (Core and the platforms still do
  not reference each other). DI registrations create the store on first use (the root key file is created then, not at
  registration). `LinuxPlatformCapabilities.SecretEncryption` is now true. The Windows DPAPI store is unchanged.
  **Limits (stated in the XML docs):** the key file protects secret files that leak on their own (backups, synced or copied
  folders), not against code running as the same user; DPAPI (Windows) or an injected `YFEX_ROOT_KEY` covers that. A libsecret
  root key is the later Linux upgrade.
- Decisions: user decisions: encrypt through YFex.Cryptography (no fifth AES implementation), and move the repo from
  `C:\Dev\YFex.Automation` to `C:\Dev\YFex\YFex.Automation` so it sits inside the ecosystem (it is not under git; moved with `mv`,
  nothing outside referenced it).
- Deviations: `PortableSecretStore` encryption is in the P-P4 scope of 11 §1; it was done in Tier 1 as an existing leak.
- Tests: YFex.Automation.Core.Tests 39 (+9: round trip with no plain text on disk, legacy migration, set replaces legacy,
  environment wins, edited file throws, copied directory without its key fails, Portable + Linux encrypted, lazy registration;
  one capability assertion flipped), Ai.Api.Tests 9, Platform.Windows.Tests 11 unchanged.
- Not verified: not run on Linux in this session (Cryptography's file permissions are covered by its own tests).
- Next: value-object detectors (`Cpf`/`Telefone` `TryFindIn` + `Add<T>()`), Profiling `PrivacyScrubber` → `TextScrubber`, UI mask
  presenter.

## 2026-11-05 · P-P2a · built

- Built: (was Tier 1 remainder, part 2 — credential records leak in YFex.Web.)
  Every `ApiCredential` record (`ApiKeyCredential`, `BasicCredential`, `BearerTokenCredential`, `OAuthClientCredential`,
  `ClientCertificateCredential`) is `[Sensitive(DataSensitivity.Secret)]` (record level: structured logs omit it) and overrides
  `PrintMembers`, so `ToString()`, interpolation and exception messages print `<redacted>` (`ApiCredential.Redacted`) in place of
  the key, secret, token or certificate password. Identifiers stay readable (`HeaderName`, `Username`, `ClientId`, `GrantType`,
  `Scope`, `Resource`, PKCS#12 length). `ClientCertificateCredential` already hid its bytes; it now also states whether a password
  is set. `YFex.Web` references the privacy generator as an analyzer only. New `YFex.Web.Tests/Credentials/CredentialToStringTests`:
  the secret is absent from `ToString`/interpolation/exception text for each type, each is classified `Secret` + `RecordLevel`, and
  a new credential type that is not added to the test list makes the coverage test fail.
- Gotchas: the compiler marks even a hand-written record `PrintMembers` with `[CompilerGenerated]`, so reflection cannot detect a
  missing override; the behavioural test plus the coverage check is what enforces it.
- Tests: YFex.Web.Tests 44 (+12); YFex.Web.Data.Tests 52, YFex.Web.Refit.Tests 35, YFex.Web.Generator.Tests 1 unchanged.
- Next: `PortableSecretStore` plain text (YFex.Automation), value-object detectors (`Cpf`/`Telefone` `TryFindIn` + `Add<T>()`),
  Profiling `PrivacyScrubber` → `TextScrubber`, UI mask presenter.

## 2026-11-05 · P-P2a · built

- Built: (was Tier 1 remainder, part 1 — TextScrubber + logging integration.)
  New project `YFex.Privacy/src/YFex.Privacy` (runtime, references YFex core only, `IsAotCompatible`): `TextScrubber`,
  `TextScrubberBuilder`, `ITextDetector`, `DetectorPrefilter`, `BuiltInDetectors`, `DetectedKinds`, `ScrubReplacement`,
  `ScrubSummary`. Built-ins of 06 §3: e-mail, card (Luhn + length + IIN 2–6), JWT, bearer, known API keys, secret assignment (key
  kept), URL query (scheme/host/path kept), IPv4 (octets ≤ 255, version context excluded) + IPv6 (BCL parser). Prefilter pass
  (`SearchValues<string>`), overlap resolution (longer wins, then higher sensitivity), fail closed on regex timeout, truncation
  marker.
  YFex.Logging: references `YFex.Privacy`. `LoggingBuilder.Redaction(r => r.PersonalData(Mask|Omit).BuiltInDetectors(...).Detect(...)
  .MaximumInputLength(n))`, `RedactionOptions` on `LoggingOptions`, config section `Redaction` (`PersonalData`, `Detectors`,
  `MaximumInputLength`), `PrivacyLogTextScrubber` (the adapter), `ILogTextScrubber.OmitMaskedText` (default member) honoured by
  `RecordFormatter` and `PortableFields`. The engine's default scrubber is now the privacy one; `InterimLogTextScrubber` stays for
  tools without the engine. Memory and live-tap sinks now get the engine's scrubber (they always used the interim one before).
- Commits: YFex.Privacy 39a4530 (found in git during migration)
- Decisions: user decisions: the scrubber lives in Privacy; Logging references Privacy (option A, never the reverse); logging gets
  a `.Redaction(...)` policy section, configurable from code and `appsettings.json`.
- Deviations: (1) No `ScrubContext` / `Redactor` / pseudonyms yet: the replacement mode is fixed per scrubber
  (`ScrubReplacement.Label` or `.Mask`). Logs use masks by default (consistent with typed values in Tier 1), `Omit` uses labels.
  `Hash` waits for `Pseudonymizer` (Phase 2). (2) New built-in `LongDigitRuns` (not in `All`): fail-closed fallback for national
  documents until value objects expose `TryFindIn` (⚑P18, `Add<T>()` not built). Logging enables it by default, so CPF/phones in
  exception messages stay masked like before; it also masks barcodes, NF-e keys and timestamps in free text. Remove it once
  `Cpf`/`Telefone` detectors exist. (3) Redaction is read once at `Build` (reloads do not change it). The secret detectors are
  mandatory: removing any is a startup problem. (4) `ExceptionScrubbing` and `PropertyRedactor` (06 §6) not built: the logging
  sinks already scrub exception messages.
- Tests: YFex.Privacy.Tests 41 (new), YFex.Privacy.Generator.Tests 18, YFex.Logging.Tests 65 (+7; 4 existing expectations moved
  from `***@***` to the core e-mail mask `a***@x.com`), YFex.Logging.Generator.Tests 16. AOT: Privacy smoke (+5 scrub checks) and
  Logging smoke, 0 IL warnings, exit 0. 10 000 no-match scrubs allocate 0 B (after tiered-JIT warm-up; tier-0 code allocates).
- Next: *(superseded the same day: the user moved the UI mask presenter to last.)* UI mask presenter; existing leaks (Profiling
  scrubber/hashing, Web credential records, `PortableSecretStore`); `Cpf.TryFindIn`/`Telefone.TryFindIn` + `Add<T>()` so logging
  can drop `LongDigitRuns`.

## 2026-10-02 · P-P1a · built

- Built: (was Tier 1 — core contract + generator + logging integration, the Phase 1 part.)
  New repo `YFex.Privacy` (`privacy.slnx`, `Directory.Build.props`): `src/YFex.Privacy.Generator` (netstandard2.0; implements
  `IClassifiedData<T>` on every `[Sensitive]` type; diagnostics YFP0008 not partial, YFP0009 invalid mask, YFP0012 sensitive
  without special category, YFP0013 below the category minimum, YFP0017 generic type, YFP0018 MaskFormat ignored),
  `tests/YFex.Privacy.Generator.Tests`, `samples/YFex.Privacy.AotSmoke` (native AOT, real YFex.Domain value objects + LogWriter).
  YFex.Domain `YFex.Entity.Public`: now references YFex core and the privacy generator (analyzer only). Classified: `Cpf`
  (`***.###.###-**`, `MaskFormat = "F"`), `CpfCnpj` (CPF masked / CNPJ shown via alternatives), `Rg` (`{last:2}`), `Email`
  (`{email}`), `Telefone` (`{last:4}`), `FullName` and `PartyName` (`{initials}`). `Cnpj`/`CompanyName` unclassified. New
  `tests/YFex.Entity.Public.Tests`.
  Logging integration (YFex core `LogWriter` + repo YFex.Logging): `LogWriter.WriteClassified<T>(field, in value, floor)`,
  `WriteMaskedText(field, text, sensitivity)`, `WriteSensitive(field)`, `LogTextFlags.Masked`, `LogOmission.Sensitive`;
  `CaptureResolver` resolves `[Sensitive]` value objects (masked / never recorded), `[Sensitive]` on raw members (masked by level)
  and records classified as a whole (shape with a floor; own id kept; nested objects omitted; collections as counts);
  `RecordFormatter` renders `<redacted:sensitive>`. `YFex.Logging.Tests` references the privacy generator as an analyzer.
- Commits: YFex.Privacy 8e74475 (2026-10-17, "Initial commit: import existing project sources"; found in git during migration)
- Decisions: taken ⚑P7 (mask pattern + presets), ⚑P24 (records classified as a whole)
- Deviations: (2) Generated masks call `Masks.TryWritePattern/TryWritePreset` with the pattern literal instead of straight-line
  code (same zero allocation; far simpler generator). TryFormat is called through a constrained generic helper, so explicit
  implementations work without boxing; types that are not `ISpanFormattable` (`Email`, `Telefone`) mask their `ToString()`
  (`Telefone.ToString()` allocates). (3) New: `MaskFormat` (the real `Cpf` formats as digits by default) and `|` alternatives (one
  attribute for `CpfCnpj`). (4) Value object vs record classified as a whole is decided by kind: **struct = value object** (masks
  itself), **class/record class = record level** (`RecordLevel` flag, hidden mask, members floored in logs). (5) Logs use
  **masks** in Tier 1 (`***.456.789-**`), not pseudonyms (Tier 3). (6) Under a record floor, a nested plain object is written as
  `Sensitive` (omitted) because log shapes are registered once per type; the record's own id (`Id` or `<Record>Id`) stays
  readable. (Deviation 1 is in the P-P0a entry.)
- Gotchas: projects that declare `[Sensitive]` types must reference `YFex.Privacy.Generator` as an analyzer (the logging generator
  emits `WriteClassified<T>` and relies on the generated `IClassifiedData<T>`; generators do not see each other's output).
  `CompanyName.cs` has no namespace: use `global::CompanyName`. Pre-existing, not caused by this work: `YFex.Fiscal.Public` (and
  NFe) do not build because they still `using YFex.Entity;` (types moved to `YFex.Entity.Public`). Analyzer message rule RS1032:
  no "e.g." / "art. 5" inside diagnostic messages (periods count as sentences).
- Tests: YFex.Privacy.Generator.Tests 18 (new), YFex.Entity.Public.Tests 6 (new), YFex.Logging.Tests 58 (+3),
  YFex.Logging.Generator.Tests 16 (+1). AOT smoke: 0 IL warnings, exit 0, 1.9 MB. `LogSchema.verified.txt` gained the three
  privacy test methods (reviewed: `Nome redacted`, `Cpf redacted`, `Dispensacao shape`).
- Next: (Tier 1 remainder) `TextScrubber` + `Masks`-based UI presenter, fix of the existing leaks (Profiling scrubber/hashing,
  Web credential records, PortableSecretStore), logging `ILogTextScrubber` backed by the privacy scrubber.

## 2026-10-02 · P-P0a · built

- Built: (was Tier 1 — core contract + generator + logging integration, the Phase 0 part.)
  YFex core `YFex/src/YFex/Privacy/`: `DataSensitivity` (+ `DataSensitivityExtensions.IsPersonal/IsNeverRecorded/Max`),
  `DataCategory` (interned, 17 well-known incl. the art. 5 II categories, `Define/Get/TryGet/FromId`), `DataClassification`
  (4 bytes, `Max`, `AtLeast`) + `DataClassificationFlags` (new `RecordLevel`), `SensitiveAttribute` (new `MaskFormat`),
  `IClassifiedData` / `IClassifiedData<TSelf>` (Classification, Classify, MaxMaskedLength, TryWriteMasked; boxed view via default
  interface members), `Classified` (Static/Of/TryMask/Mask), `Masks` + `MaskPreset` (pattern with `|` alternatives, email,
  initials, last/first N, ip, hidden; all fail closed, zero allocation).
- Commits: YFex 9d3ceeb (2026-10-08; found in git during migration)
- Decisions: user decided ⚑P1 (new sibling repo `C:\Dev\YFex\YFex.Privacy`), ⚑P2 (declaration contract in YFex core); scope =
  core contract + generator + logging integration (Masks/TextScrubber runtime and the existing leaks are next); taken ⚑P3, ⚑P4
- Deviations: (1) Tier 1 core = 9 types, not 16: `DataSubjectKeyAttribute`, `NotPersonalDataAttribute`,
  `SensitiveTypeAttribute<T>`, the personal-data shapes/visitor/registry, `CanonicalForm`, `TryFind` and `SubjectKind` wait for
  their tiers (canonical form + TryFind come with pseudonyms and the scrubber); they are P-P0b.
- Tests: YFex.Tests 140 (+28)
- Next: P-P1a

## 2026-10-02 · docs · decided

- Built: scoping by legal requirement and tier (00): ⚑P3 clarified (developers only write `Personal`, `PersonalIdentifier`,
  `SensitivePersonal`, `Financial`, `Secret`; `Cnpj` and `CompanyName` get no attribute); ⚑P5, ⚑P6, ⚑P22, ⚑P23 moved to Tier 3;
  ⚑P24 and ⚑P25 added; art. 14 correction in 04 §12 and catalog C7 (00 §5).
- Decisions: user decided ⚑P1, ⚑P2

## 2026-10-01 · docs · built

- Built: design written (README, 01–13): classification, generator and inventory, consent and purposes, redaction and
  cryptography, free-text scrubbing, data-subject rights, integrations, examples, pitfalls, phases.
- Deviations: the date is the oldest file date of the folder; the old text recorded none.
