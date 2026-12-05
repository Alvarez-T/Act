# YFex.Studio — Log

## 2026-12-04 · docs · built

- Built: converted to the yfex-doc-format layout (README, decisions.md, log.md). The old README's sections 1–5 moved to 07;
  its decision table and 02's decisions log to decisions.md, with the full text of long rows in 08; its Status paragraph to
  the entries below. 02 was over the size limit: its sections 9–17 moved to 09 (renumbered 1–9; 02 keeps a pointer per old
  number) and its §0 (verdict, revision 2 delta, decisions log) to 07 §6. Phases renamed: CP0 → C-P0, CR1 → C-P1, CD1 →
  C-P2, CD2 → C-P3, new screens P1/P2 (09 §7) → C-P4/C-P5, CK1 → C-P6, CE1 → C-P7, "Field access" → C-P8. The phase
  dependencies on other projects (Notifications N2, Forms and DataGrid seams, Authorization) are carried by ⚑C19–C21 and
  ⚑C51–C53 and by the Requests table.
- Decisions: ⚑C40, ⚑C41, ⚑C48, ⚑C49, ⚑C50 recorded as `taken 2026-11-26` (written as proposals and built as the interim
  default without the user's answer); ⚑C25 merges the README's phase-order proposal with 06's newer `YFex.Revisions` timing
  proposal (2026-11-27), see questions.md; ⚑C16 kept open although the user chose its name and one configuration type, see
  questions.md
- Not verified: the uncommitted C-P0 work in YFex.Capabilities, YFex.Cqrs, YFex.Validation and YFex.Studio was not built or
  tested during the conversion

## 2026-11-29 · docs · built

- Built: the design-mode surface was planned in YFex.UI ([studio-design-mode](../../../../YFex.UI/docs/plans/studio-design-mode/README.md),
  ⚑DZ1–DZ44; Studio adds `YFex.Studio.Designer` and `YFex.Studio.Avalonia`, ⚑DZ31); the Reports design
  ([documents 03](../documents/03-reports.md), ⚑RP2, ⚑RP8, ⚑RP10) proposes user-built reports as a Studio level.

## 2026-11-27 · C-P0 · building

- Built: C-P0 (was CP0) so far, all uncommitted: record access (`[Readable]` / `[Buildable]`, generator side in
  YFex.Validation; Cqrs verbs `.Readable()` / `.Buildable()` on the command, query and event builders); the Cqrs invoker table
  (`YFexMessageInvokers.All` per assembly, `MessageInvokerTable`, `MessageOutcome`, 02 §7.2); `CapabilityUse` with
  `.AvailableTo` / `.AvailableToAll()` on the view-model profile and as CQRS builder verbs stored in Cqrs `MessageFeatures`
  (⚑C34, ⚑C35, ⚑C40, ⚑C45, ⚑C46); event payloads (`b.Event<T>().ReadablePayload()`, `EventPayloads`, ⚑C41; YFex.Cqrs gained
  `b.Event<T>()` for single events and `Feature(...)` on the query and event builders, with the user's go-ahead); capability
  key → invoker: `CapabilityGate` (core, every use, per scope), the users' table `CompiledCapabilityRegistry.UserBuilt` /
  `UserBuiltFor` with `CapabilityGate.ListUserBuilt(caller)`, `CqrsCapabilityInvoker` (bridge, the agent's `Invoke` under
  `Ai`), `CapabilityFlags.Invocable` (⚑C48–C50); the repo skeleton `YFex.Studio/studio.slnx` with empty `YFex.Studio.Public`
  (core only) and `YFex.Studio.Reactions`, `YFex.Studio.Tests` (reference check).
- Tests: skeleton Release build 0 warnings, 2/2
- Next: a JSON `IMemberSource` for AI tool arguments (YFex.Validation), the Studio catalog adapter (⚑LB33)

## 2026-11-27 · docs · decided

- Built: C-P1 plan written at the user's request ([06](06-cr1-reactions-plan.md)), ⚑C51–C55 issued. User rule for plans that
  need another library: explain it, put the request into that library's own plan, and keep the Studio step blocked on that
  project; Studio builds no stop-gap (06 §4).
- Decisions: user decided the name of ⚑C16's configuration type, `IViewConfiguration<T>` (forms ⚑FM64)

## 2026-11-26 · docs · decided

- Built: renamed from YFex.Composer (⚑C33): folder `docs/internal/composer/` → `docs/internal/studio/`, packages
  `YFex.Composer.*` → `YFex.Studio.*`, permission and key prefixes `composer.` → `studio.`; older designs elsewhere still say
  "Composer" and mean this library. Repo skeleton created (`YFex.Studio`, `studio.slnx`, empty `.Public` + `.Reactions`), no
  feature code, not committed.
- Decisions: user decided ⚑C8–C15, ⚑C17 (may be revisited), ⚑C18, ⚑C32–C35, ⚑C39, ⚑C42, ⚑C45, ⚑C46; revised with the user
  ⚑C16 (the user prefers one configuration) and ⚑C36 (how the draft becomes code is left for later); taken ⚑C40, ⚑C41, ⚑C48,
  ⚑C49, ⚑C50 (built as proposals)

## 2026-11-25 · docs · decided

- Built: design family set up from the user's request: admins should change existing pages (show, hide, move, add fields and
  buttons, lock who may change what), copy a page into a per-tenant version that can later become CustomLogic code, and set
  up "when X happens, do Y" ("notify me on WhatsApp when ACME orders more than 5k"). `composer-design.md` moved to 02 with
  its section numbers unchanged; ⚑C7–C31 issued; prefix ⚑C checked unused in `docs/`.
- Decisions: user decided ⚑C7

## 2026-11-18 · docs · built

- Built: ⚑C6 asked (user-defined questions in composed steps through YFex.Inference, ⚑IF22)

## 2026-10-01 · docs · decided

- Decisions: user decided ⚑C1 (Phase X approved; X.0–X.4 implemented the same day, uncommitted), ⚑C2, ⚑C3, ⚑C4, ⚑C5

## 2026-09-30 · docs · built

- Built: `composer-design.md` revision 2 (working name YFex.Studio): re-based on YFex.Validation and YFex.Rules, which did not
  exist when revision 1 was written on 2026-09-29 (delta in 07 §6.1)
