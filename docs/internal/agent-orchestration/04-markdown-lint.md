# 04 — Markdown lint: what `ydoc lint` checks and the format changes B1–B7

This file explains the lint built in AO-P1e and the seven format changes it proposes. It is not a design. The source is the build log
`build/ao-p1e.md` and the draft `YFex.AgentKit/experiments/p1e/skill-tools-section.md`. Nothing in the skill has changed,
and each of B1–B7 is your decision. Numbers come from `ydoc lint --summary`, run 2026-12-03 while this file was written.

## 1. What the lint is

**In one sentence:** `ydoc lint` is a set of unit tests for Markdown. The thing tested is a design file. The expected
result is the yfex-doc-format skill. A failure looks like a compiler error, `path:line: L-XX-n message`, and the
command exits with code 1.

**Where the rules come from.** The skill already has an indexer spec (`~/.claude/skills/yfex-doc-format/reference/indexer-spec.md`).
For each element (Status line, Now, decision row, log entry, part section, brief, memory), the spec gives the exact
pattern and names the lint that fails when a document breaks that pattern. Until now nothing ran those lints. `ydoc` now
runs them all. Every pattern sits once in `YFex.AgentKit/src/YDoc/YDoc.Core/DocFormat.cs`, and the checks are in
`Linter.cs`.

**How to read a rule id.** `L-PT-4` means Lint, area PT, rule 4. The area tells you which part of the spec the rule
comes from:

| Area | Checks | Spec |
|---|---|---|
| ST, NOW, RD | README Status line, `## Now`, the fixed README headings | §2, §3, §4 |
| TB, SC, DC, RQ | fixed table headers, state cells, decision rows, requests | §5 |
| LG | log entries (`log.md`, `log-archive.md`, `build/*.md`) | §6 |
| PT | part files `NN-*.md`: H1, numbered H2, sizes, section references | §7 |
| BR, MM | briefs and memories | §8, §9 |
| SZ, ID | file sizes; ids whose prefix is in the registry | §10, §1 |

The spec implies three rules without giving them ids. The tool names them `L-SC-4`, `L-LG-5` and `L-DC-7` (⚑AO77).

**Scopes.** The lint has three scopes:

- **file:** one file on its own (headings, fields, sizes).
- **design:** compares files inside one design. It checks the Status line's `open` count against the decision rows,
  Now against the rows, and Phases against the log, and it resolves `02 §3`.
- **workspace (default):** checks across designs. It finds an id defined twice (`L-DC-1`), checks requests against the
  owner's row (`L-RQ`), finds overlapping brief ranges (`L-BR-5`) and checks the prefix registry (`L-ID-1`).

| Run | Gives |
|---|---|
| `ydoc lint` | every violation in every design (at most 6 lines per file; the full list is saved to `%TEMP%/ydoc/lint.txt`) |
| `ydoc lint agent-orchestration` · `ydoc lint <path>` | one design or one file |
| `ydoc lint --summary` | one line per design with counts per rule |
| `ydoc lint --rule L-PT` · `--new` · `--scope file` | filters: rules starting with that text; only designs in the format; one scope |
| `ydoc lint --templates` | the golden test (below) |

**What the golden test guarantees.** `ydoc lint --templates` fills in every template of `templates.md` and lints it at
file scope. It also lints the skill's example design `example-actors` at design scope. Today the templates pass, and
the example has exactly 4 known violations:

```
example-actors/README.md:31: L-PT-4 README §1: README.md has no section 1
example-actors/README.md:39: L-LG-3 AC-P0 is `pushed`, its newest log entry (2026-11-05) says `built`
example-actors/README.md:40: L-LG-3 AC-P1a is `pushed`, its newest log entry (2026-11-05) says `built`
example-actors/log.md:5: L-PT-4 README §1: README.md has no section 1
```

`YDoc.Tests` lists these four and fails on any other (⚑AO84). The skill's examples and the tool therefore cannot drift
apart without a test failing. That is all it guarantees. Real designs can still fail, and §2 shows that they do. B3 and
B4 would clear the four.

**Lookup and lint are one parser.** `ydoc <design> <ref>` opens one section with its line span. L-PT-4 fails any
reference that this lookup cannot open. So any reference the lint accepts is one an agent can open:

```
$ ydoc agent-orchestration 03 §6.3
YFex/docs/internal/agent-orchestration/03-ao-p1-report.md:171-192: 03 §6.3 H3 and Markdown: do the tools and the skill agree? (1.5K)
### 6.3 H3 and Markdown: do the tools and the skill agree?
…
$ ydoc agent-orchestration 01 §1.3
ydoc: 01-boundaries.md has no section 1.3; sections: §1 §2 §3 §4 §5 §6 §7
```

**The two hooks.** Both are built and tested offline. Neither is installed yet (that happens in AO-P2).

- `ydoc hook h3md` (before a Read or `cat` of a `.md` over 30 KB, first time per session) blocks the whole read and
  returns an outline in doc-format ids instead (⚑AO76). The real output for `03-ao-p1-report.md`, with the threshold
  lowered to 10 KB for the test:

  ```
  Not read: 03-ao-p1-report.md (17.6 KB, 261 lines, part 03 of design agent-orchestration). Outline, as line spans and doc-format ids:
  6-16: 03 §1 Summary (1.3K)
  141-233: 03 §6 Answers to the user's questions of 2026-12-03 (6.3K)
    171-192: 03 §6.3 H3 and Markdown: do the tools and the skill agree? (1.5K)
  One part: Read with offset/limit, or ydoc agent-orchestration 03 §1. Whole file: Read again.
  ```

- `ydoc hook lint` (after an Edit or Write of a design `.md`) adds at most 10 violation lines to the agent's context.
  In an old design it reports only the lines the edit wrote (⚑AO75). The real output after a row `⚑GD7` with `✅` and
  `01 §9` was added to a test design:

  ```
  yfex-doc-format lint after this edit:
  …/demo-edited/README.md:3: L-ST-2 Status says open 2, decisions hold 3 open rows
  …/demo-edited/README.md:3: L-ST-3 Status says prefix up to ⚑GD6, decisions define ⚑GD7
  …/demo-edited/decisions.md:11: L-DC-5 ⚑GD7 row holds the state symbol ✅
  …/demo-edited/decisions.md:11: L-PT-4 01 §9: 01-golden.md has no section 9
  ```

  In the live run L2, the agent fixed the Status line and Now itself after seeing these lines
  (`build/ao-p1e.md:79`). Offline, each hook costs about 10 ms on top of process start. Live, the lint hook took
  221–625 ms on a loaded machine, against a budget of 150 ms. That budget is not yet verified.

## 2. What it found

Today's run gives 1,208 violations in 42 of 43 designs. The build log recorded 1,206 earlier the same day. The 2 new
ones come from work done since then:

- `README.md:41` L-LG-3: AO-P1e is built, but the Phases row still says `planned`.
- `build/ao-p1b.md:3` L-LG-5: the new PoC-2 heading reads `AO-P1d (PoC-2, builds live)` where a phase id belongs.

The coordinator is editing this design's README while this file is written, so agent-orchestration's own count keeps
moving. A rerun after this file was finished gave 1,209: the AO-P1e mismatch had been fixed, and an AO-P1d mismatch and
a `⚑AO41` in Now with no row had appeared. The table below is the 1,208 run.

| Cause | Rules | Count | Old designs only? |
|---|---|---|---|
| README not in the format (written before it existed) | L-ST-1 39, L-RD-1 271, L-RD-2 218 | 528 | yes |
| Part files not in the format (unnumbered H2, wrong H1, other table headers) | L-PT-2 154, L-PT-1 10, L-TB-1 19 | 183 | yes |
| Broken section references | L-PT-4 | 288 | no (agent-orchestration 11, inference 2) |
| Build logs that are not entries | L-LG-5 | 109 | no (agent-orchestration 22, chat 41, posts 46) |
| Oversize files, sections, rows, Status lines | L-PT-3 36, L-SZ-1 29, L-SZ-4 21, L-ST-5 2, L-DC-2 2 | 90 | mostly |
| Phases ahead of or behind the log | L-LG-3 | 4 | no (axaml-designer 3, agent-orchestration 1) |
| `briefs/shared.md` is not a brief | L-BR-1 | 4 | no |
| Now against the decision rows | L-NOW-2 1, L-NOW-3 1 | 2 | no (agent-orchestration) |

The 288 broken references break down by cause:

- **158 or more cite another design without a link,** for example `Offline 05 §2.3` or `authorization 10 §2.3`. The
  spec resolves a reference in the same design unless it is a link (templates §10). So the lint looks for `05 §2.3` in
  the wrong design.
- **80 are `§n.m` references where `§n` exists but has no `### n.m` heading.** About 45 of these are the cross-design
  case above.
- **The rest point to numbers that are gone:** parts that were renumbered, or `README §n` in READMEs with unnumbered
  headings.

None of B1–B7 touches the cross-design case. Fixing it means either writing the link or teaching the lint to read
`<design> NN §n`. That is a separate question for later.

Four real violations and their fixes:

| Violation | The line | Fix |
|---|---|---|
| `cryptography/01-current-state-and-inventory.md:60: L-PT-4 05 §2.3` | `… Offline 05 §2.3 IBundleSigner ring …` | write the link, e.g. `[offline 05 §2.3](../offline/05-….md)`; the lint then checks it in offline |
| `agent-orchestration/briefs/ao-p1c-owners.md:18: L-PT-4 01 §1.3` | `…the 25k working-set budget of 01 §1.3` | `01 §1` is a numbered list, and item 3 has no heading: cite `01 §1`, or make it `### 1.3` (B1) |
| `agent-orchestration/build/ao-p1a.md:101: L-LG-5` | `## 1. RoselYn.MCP per tool (⚑AO9)` | `### 1. RoselYn.MCP per tool (⚑AO9)` under the entry heading (B2) |
| `axaml-designer/README.md:34: L-LG-3` | `AX-P2` is `pushed`, newest log entry `built` | add a `## <date> · AX-P2 · pushed` entry (B3) |

**What accepting B1–B7 would remove.** No change removes violations by itself, except in the skill's example. Each
change turns a class of violations into something an author can fix in a small edit:

- B3 + B4 clear the golden test's 4 at once.
- B6 + renaming one H1 clears 4.
- B4 + rewording one line clears 1 (inference `log.md:6`).
- B2 + demoting headings clears up to 106 of the 109 L-LG-5. The chat and posts logs also need an entry heading added.
  The other 3 are entry headings with a non-phase subject.
- B3 + three push entries clears 3.
- B1 makes about 35 references fixable by adding a heading.
- B7 *adds* L-ID-1 violations until the registry lists every prefix in use.

## 3. The seven changes

### 3.1 B1 — numbered subsections `### n.m` get ids

**Today.** Spec §7 defines a section only as an H2, `## n. Title` (`indexer-spec.md:103`). Yet its reference regex
accepts `§n.m` (`indexer-spec.md:26`), and `ydoc` already resolves `### n.m` headings, as `03 §6.3` above shows.
**Problem.** Authors also cite list items. `briefs/ao-p1c-owners.md:18` cites `01 §1.3`, meaning point 3 of a numbered
list. An agent cannot jump to it. Eighty references are like this.
**Change.** A `### n.m Title` under `## n.` defines `NN §n.m`. L-PT-2 also checks that an H3 number starts with its
H2 number.

```markdown
Before (01 §1)                                After
## 1. Principles                              ## 1. Principles
3. **The owner's working set fits in about    ### 1.3 The owner's working set fits in 25k tokens
   25k tokens**: its designs' Status lines…   Its designs' Status lines…
```

**Pros.**
- Part files already have 848 numbered H3 headings, and none is numbered wrong.
- About 600 `§n.m` references resolve today.
- `03 §6.3` opens 1.5 KB where `03 §6` opens 6.3 KB.

**Cons.** One more number to keep stable, and list items must become headings before anyone can cite them.
**Alternative.** Forbid `§n.m` and cite `§n` only. That breaks about 600 working references and makes every jump coarser.
**Recommendation:** yes.

### 3.2 B2 — build logs may carry tables and `###` parts after the fields

**Today.** In log files, every H2 is an entry heading with fixed fields (spec §6, `indexer-spec.md:92`). A build log
uses the same format (`templates.md:147`).
**Problem.** The shared brief asks child sessions to put measurements, `taken` ⚑ rows and proposed changes in their
build log (`briefs/shared.md:9`), and the format has no place for them. So:
- every AO build log adds `## 1. …` and `## Decisions taken` (`build/ao-p1a.md:101`, `:303`);
- the chat and posts build logs are only numbered parts with no entry heading at all
  (`YFex.UI/docs/plans/chat/build/chat-bar-and-chips.md:7`).

That adds up to 109 L-LG-5. `build/ao-p1e.md` is already written the B2 way and passes (⚑AO81).
**Change.** After an entry's fields, tables and `###` parts are allowed. At H2, a build log still holds only entries.

```markdown
Before                                        After
## 2026-12-03 · AO-P1d PoC-1 · built          ## 2026-12-03 · AO-P1d · built
- Built: …                                    - Built: …
## 1. RoselYn.MCP per tool (⚑AO9)             ### RoselYn.MCP per tool (⚑AO9)
| Tool | ms | …                               | Tool | ms | …
## Decisions taken                            ### Decisions taken
| ⚑ | State | Topic | …                       | ⚑ | State | Topic | …
```

**Pros.** It matches what child sessions must write anyway, and `ydoc … log 2026-12-03 AO-P1d` returns the whole
entry with its tables.
**Cons.** Entries get long, and parts under H3 are not addressable as `§n`.
**Alternative.** Put measurements in a part file and `taken` rows only in `decisions.md`. Parallel sessions would then
edit shared design files, which is what the shared brief forbids.
**Recommendation:** yes.

### 3.3 B3 — a push is its own log entry

**Today.** L-LG-3 fails when a Phases state is further along than the newest log entry for that phase
(`indexer-spec.md:97`). The format allows a `pushed` entry but never says one is needed.
**Problem.** The skill's own example has this mismatch:
- it marks AC-P0 and AC-P1a `pushed 2026-12-02` (`example-actors/README.md:39`);
- their newest entries say `built`;
- the push appears only in the Deviations of a `docs` entry (`example-actors/log.md:7`).

The golden test fails on this, and `axaml-designer/README.md:34-36` has the same problem.
**Change.** A push gets its own entry, with one `Commits:` line. Fix the example.

```markdown
Before (log.md)                               After
## 2026-12-02 · docs · built                  ## 2026-12-02 · AC-P1a · pushed
- Deviations: AC-P0 and AC-P1a are in         - Commits: YFex.Actors (pushed with origin/main; date checked 2026-12-02)
  YFex.Actors origin/main; …                  ## 2026-12-02 · AC-P0 · pushed
                                              - Commits: YFex.Actors (same push)
```

**Pros.** A phase's history lives only in the log (one fact, one place). "What did AC-P0 push" becomes a lookup.
**Cons.** It adds small entries, and old designs that pushed many phases need one entry per phase.
**Alternative.** Let L-LG-3 accept a `docs` entry that names the phase. The lint would then have to read prose, which
the spec's "no heuristics" rule excludes.
**Recommendation:** yes.

### 3.4 B4 — no `§` for sections that no longer exist

**Today.** Every `NN §n` and `README §n` must resolve (L-PT-4).
**Problem.** The example's Files row says the old README sections moved to 06 (`example-actors/README.md:31`), and its
log says the same (`log.md:5`). The README no longer has numbered sections, so both lines fail.
`inference/log.md:6` copied the pattern.
**Change.** Name old sections by title.

```markdown
Before                                                  After
| 06-why-scope-packages.md | the old README §1 Why,     | 06-why-scope-packages.md | the old README's Why, Scope,
  §2 Scope, §3 Packages, §4 Shape in one screen |         Packages and Shape in one screen |
```

**Pros.** The example teaches the right habit, and no agent chases a dead reference.
**Cons.** The old numbers are lost to someone reading old commits.
**Alternative.** Exempt log files from L-PT-4. That would hide 14 references in log and build files, and most are
live references that broke (`02 §5.1` in `build/ao-p1a.md:175`), not history.
**Recommendation:** yes.

### 3.5 B5 — several prefixes on one Status line

**Today.** The Status regex takes one prefix (`indexer-spec.md:37`).
**Problem.** `YFex.UI/docs/plans/posts/README.md:3` holds three plans and writes
`prefix ⚑MD1–MD49, ⚑PS1–PS99, ⚑BL1–BL44 · open all · next PS-P3 (§9.4)`. It fails L-ST-1, so no design-scope lint
runs for posts. B5 alone does not fix posts: `open all` and `next … (§9.4)` also fail, and its README uses numbered
H2s, not the fixed headings (L-RD-1 9).
**Change.** Allow a list of prefixes. L-ST-3 checks each prefix's maximum, and `open` stays one total.

```markdown
Before: > Status: building 2026-12-03 · prefix ⚑MD1–MD49, ⚑PS1–PS99, ⚑BL1–BL44 · open all · next PS-P3 (§9.4)
After:  > Status: building 2026-12-03 · prefix ⚑MD1–MD49, ⚑PS1–PS99, ⚑BL1–BL44 · open <n> · next PS-P3
```

**Pros.** One design can keep several plans without renumbering about 190 ids.
**Cons.** Only posts needs it, and posts needs a migration anyway. The regex gets harder to read.
**Alternative.** The draft's "alternative" (widen the regex, check per prefix) is how B5 would be built, not a
different choice. The real alternative is one prefix per design: split posts into media, social posts and blog.
**Recommendation:** yes, low priority. Apply it when posts is migrated.

### 3.6 B6 — the shared-rules file of a brief set is not a brief

**Today.** Every `briefs/*.md` is a brief: an H1 `# Brief:` with Goal, Do, Done when and Report (spec §8). Templates
say shared rules go in one file that the briefs cite (`templates.md:174`), but they give that file no shape.
**Problem.** `briefs/shared.md:1` is `# Brief: shared rules for the AO-P1 sessions`, a list of bullets with no fields.
It fails L-BR-1 four times.
**Change.** That file starts with `# Shared: <name>`, and L-BR skips it.

```markdown
Before                                           After
# Brief: shared rules for the AO-P1 sessions     # Shared: rules for the AO-P1 sessions
- **Folders.** Each session writes only…         - **Folders.** Each session writes only…
```

**Pros.** A one-word edit, and the file states what it is.
**Cons.** One more H1 form to know.
**Alternative.** Give it the brief fields. A `Goal`/`Do`/`Report` for a list of rules would be fake fields. The draft
also suggests marking it by file name (`briefs/_shared.md`); the H1 alone is enough.
**Recommendation:** yes, with the H1 marker.

### 3.7 B7 — create the prefix registry

**Today.** An id with an unregistered prefix fails L-ID-1 (`indexer-spec.md:30`). Templates §9 proposes
`YFex/docs/internal/prefixes.md` (`templates.md:207`). The file does not exist, so the lint skips L-ID-1 and prints a
note (⚑AO83). `inference/README.md:10` waits on it: "register prefix IF once the prefix registry exists".
**Problem.** Nothing stops two designs from taking the same prefix. The design files use 64 decision prefixes, and 14
of them are one letter (N, O, I, P, …), older than the "2–3 capitals" rule.
**Change.** Create the file with one row per prefix in use.

```markdown
| Prefix | Kind | Owner | Since |
|---|---|---|---|
| AO | decision, phase | YFex/docs/internal/agent-orchestration | 2026-12-03 |
| IF | decision, phase | YFex/docs/internal/inference | 2026-11-18 |
```

**Pros.** Ids resolve to a design without guessing, and new prefixes are checked as they are written.
**Cons.** 64 rows to write and keep current. Until every prefix is listed, L-ID-1 adds violations.
**Alternative.** Keep L-ID-1 off.
**Recommendation:** yes. A session can generate the rows from the Status lines and decision tables.

## 4. Summary

| Change | What authors and agents do differently | Effect on today's counts | Recommendation |
|---|---|---|---|
| B1 `### n.m` ids | number H3 as `n.m`; cite `NN §n.m` only for a heading | none at once; about 35 fixable by adding a heading | yes |
| B2 build-log parts | measurements and `taken` rows go under `###` inside an entry | up to 106 of 109 L-LG-5 after the logs are rewritten | yes |
| B3 push entry | write `## <date> · <phase> · pushed` when pushing | golden L-LG-3 2; axaml-designer 3 once entries are added | yes |
| B4 no dead `§` | name removed sections by title | golden L-PT-4 2; inference 1 | yes |
| B5 prefix list | a multi-plan design lists its prefixes | 0 until posts is migrated | yes, low priority |
| B6 `# Shared:` | the shared-rules file starts `# Shared:` | L-BR-1 4 | yes |
| B7 `prefixes.md` | register a prefix before using it | turns L-ID-1 on; adds violations until all 64 prefixes are listed | yes |
