# 02 — Tools and hooks

## 1. Baseline

Source: agent read telemetry, YFex workspace, 30 days before 2026-12-03 (376 sessions). Characters are tool-result
characters the model received.

| Tool use | Calls | Result chars | Avg | Note |
|---|---|---|---|---|
| Bash `grep` / `rg` (no dotnet) | 11,580 | 29.0M | 2.5K | symbol lookups: `grep -rn "X\|Y\|Z"`, then a `sed -n a,bp` range |
| Bash `sed -n` / `cat` / `head` / `tail` | 3,535 | 18.6M | 5.3K | reading members or whole files |
| Read tool | 2,037 | 12.0M | 5.9K | |
| Bash `git` | 2,068 | 4.9M | 2.4K | |
| Bash `python` | 3,158 | 2.3M | 0.7K | mostly edit scripts |
| Bash `dotnet build` | 2,154 | 1.9M | 0.9K | 98.6% of build/test calls already pipe through grep/tail/head |
| Bash `dotnet test` | 2,078 | 1.5M | 0.7K | |
| Grep tool | 268 | 0.5M | 2.0K | |
| RoslynMcp (all tools) | 4 | — | — | configured in no session today; pins Roslyn 4.11, which misparses C# 14 |

C# navigation is 57% of Bash output (36.8M chars, 12,576 calls); reading and grepping `.md` adds 19.9M
(`build/ao-p1a.md` §3).

Findings:

1. **Search and reading dominate.** grep plus sed/cat/head/tail return 47.6M of the 65.5M characters of Bash output (73%),
   and the Read tool adds 12.0M. Code navigation is the largest lever.
2. **Agents' build filters lose errors.** In 22 replayed failures the three most common filters lost 235–266 of 297
   items that must show, and they force 270 re-runs a month (5.9% of build/test calls, about half of them avoidable).
   `ybuild`/`ytest` lose 0, print 91% fewer characters than raw `dotnet`, and about as many as the filters
   (`build/ao-p1b.md` §1–§2).
3. **Available is not used.** RoslynMcp had 4 calls in 30 days, yet `00-start-here` §3 and the infrastructure map still
   prescribe its tools (⚑AO18). `ycs` got 0 calls from the model in three hooked runs. A tool reaches the model only when a
   hook puts it in the model's path (⚑AO64).

## 2. Principles for tools

1. **Speak the model's dialect.** grep-like `path:line: text` output, Unix-style verbs, `--help` under 30 lines.
2. **CLI first** (⚑AO9): no schema tokens, no cache churn, usable by any agent runtime and by people. Warm semantic
   state, where needed, sits in a daemon behind the CLI, never in an MCP server (⚑AO32).
3. **Never hide.** A condensed output ends with the path of the full output, and the exit code is the real one (⚑AO48).
4. **Deterministic and bounded.** Stable order, no timestamps, a hard cap ending in the command that prints the rest
   (⚑AO37).
5. **Ids and paths, not prose.**
6. **Code for `ycs`, text for grep** (⚑AO39): ids, SQL and words in comments or strings stay with grep.

## 3. Tools

On the plugin's `bin/`, which Claude Code puts on the Bash tool's PATH while the plugin is enabled.

| Tool | Replaces | Output | Phase |
|---|---|---|---|
| `ycs def [kind] <name>` | `grep -rn "class X\|interface X"` sweeps | `path:line: signature  // in Container` (⚑AO33); a leading kind word (`class`, `record`, `method`, `type`) filters | AO-P1a |
| `ycs outline <file\|dir>` | `cat` or `sed -n 1,400p` of a whole file | members with line spans, no bodies; `--api` for public only | AO-P1a |
| `ycs show <Type.Member\|F.cs:a-b>` | `grep -n` then `sed -n a,bp` | that member, or exactly the range asked (never snapped to a member, ⚑AO39) | AO-P1a |
| `ycs refs <name> [paths]` | `grep -rn name` on `.cs` | code uses without comments and strings, grouped by file, 80 hits (⚑AO37) | AO-P1a |
| `ycs api <repo\|project>` | reading a repository to learn its surface | public types and signatures | AO-P1a |
| `ycs check <file>` | building to find a syntax slip | `path:line:col CSxxxx message` | AO-P1a |
| `ybuild <dotnet build args>` | `dotnet build … 2>&1 \| grep -E …` | `FAILED n errors`; notable warnings first (CS8785 …); `path:line:col CODE message` plus the source line; one error repeated in a file on one line; `(net8.0 only)` when not on every framework; warnings counted; log path (⚑AO43) | AO-P1b |
| `ytest <dotnet test args>` | `dotnet test … \| tail` | `FAILED f of n tests`; per failure the assertion, the first user frame and its line, the test's output; same failure grouped (⚑AO44) | AO-P1b |
| `ycard <agent\|which path\|sizes>` | reading `AGENTS.md` and design READMEs to orient | owner card ≤ 1.5 KB: repositories, Status lines, Now, open ⚑ count, rules | AO-P1c |
| `ydoc <⚑id\|phase\|design [ref]>` | reading a 60 KB `decisions.md` for one row | the row, the phase row, a design's Status and Now, or one section by reference (`02 §3`, `README#now`, `log <date> <subject>`) with its line span | AO-P1c, AO-P1e |
| `ydoc lint [path]` | nothing (no check existed) | the indexer-spec lints as `path:line: L-XX-n message`; exit code for CI; golden test against the skill's templates (⚑AO84); explained in [04](04-markdown-lint.md) | AO-P1e |

Notes:
- `ycs` parses syntax only, with the SDK's own Roslyn (⚑AO30): no MSBuild workspace, no file locks, any number of
  processes at once (⚑AO63, 24–32 processes tested). A folder that is not a Git repository searches each child repository
  (⚑AO34). Index: one TSV per repository, 55–125 ms warm on YFex.UI (⚑AO20).
- The semantic four (implementations, callers, inheritance, dry run) wait for a daemon behind `ycs` (⚑AO32); demand is
  88 of 18,483 greps a month.
- `ybuild`/`ytest` wait for another ybuild/ytest writing the same outputs (⚑AO67) and give each run its own log slot
  (⚑AO68). They never change `--artifacts-path` (⚑AO41).

## 4. Hooks

One Native AOT dispatcher `yhook <event>` reads the hook JSON on stdin (⚑AO10); during AO-P1 the hooks live in `ycs hook`,
`ycard hook`, `ydoc hook` and `yhook-h2` (⚑AO35, ⚑AO52). On the desktop build 2.1.334 the `if` field filters per
subcommand, also after `cd … &&`, `;`, loops and env prefixes; a call it skips starts no process (⚑AO65). The exe keeps
its own check, because the npm 2.1.84 ignores `if`. Process start alone is 25–35 ms on this PC, so budgets count the
exe's own time. The user settings' async telemetry hooks stay as they are.

| Hook | Event and filter | Does | Budget (exe) | ⚑ |
|---|---|---|---|---|
| H1 | SessionStart `startup\|clear\|compact` | home card, plus the rule line "before reading another boundary's designs or ⚑ rows, call its owner" | ≤ 1.5 KB, once | ⚑AO7, ⚑AO71 |
| H2 | PreToolUse Bash `if Bash(dotnet *)`, PowerShell `if PowerShell(dotnet *)` | `updatedInput`: each build/test statement through `ybuild`/`ytest`, trailing filters dropped; no `permissionDecision` (94% of Bash, 90% of PowerShell build/test calls) | 16 ms median | ⚑AO11, ⚑AO45, ⚑AO46, ⚑AO65, ⚑AO66 |
| H3 | PreToolUse Read, and Bash `cat`/`sed -n 1,N`/`head -N` (H3b): a `.cs` over 400 lines, first whole read in the session | deny; the reason is the outline and "Read again for the whole file" | 37–52 ms | ⚑AO12, ⚑AO31 |
| H3md | same trigger on a `.md` over 30 KB (`ydoc hook h3md`) | deny; outline as `a-b: <id> <title> (size)` plus the `ydoc` command | < 150 ms | ⚑AO62, ⚑AO76 |
| H4 | PostToolUse Bash and Grep, no `if` | `updatedToolOutput`: hits under `.claude/worktrees`, `_Backup`, `_ignore`, `bin`, `obj` removed and counted, same output shape | 19–31 ms | ⚑AO12, ⚑AO36, ⚑AO61 |
| H5 | PreToolUse Edit\|Write\|MultiEdit | boundary guard: a file outside the home boundary returns the owner and a brief skeleton; warn, `YCARD_GUARD=deny` to block; nothing outside the workspace | < 15 ms | ⚑AO13, ⚑AO55, ⚑AO73 |
| H6 | SubagentStart, matcher `^agentkit:yfex-` | the owner's card as `additionalContext` | ≤ 1.5 KB | ⚑AO7, ⚑AO50, ⚑AO54 |
| H7 | PostToolUse Edit\|Write on `.cs` | syntax-only parse of that file; on errors, `additionalContext` with `path:line:col CSxxxx` | 39 ms | — |
| H8 | Stop, SubagentStop | done gate: `.cs` edited since the last green `ybuild` blocks once (`stop_hook_active` prevents loops); not built | < 15 ms | ⚑AO15 |
| H9 | UserPromptSubmit | one router line when the prompt names another boundary's repository; skips `<task-notification>` prompts | < 15 ms | ⚑AO14, ⚑AO56, ⚑AO74 |
| H10 | PreToolUse Grep on C# scope with an identifier pattern | dropped (⚑AO103): Opus greps through Bash, 0.05 triggers a session; was: deny once with the `ycs refs`/`def` answer | — | ⚑AO38, ⚑AO60, ⚑AO103 |
| H11 | PreToolUse Read\|Grep\|Glob into another owner's designs (`ycard hook h10`) | dropped: fired 0 times (05 §1); was: warn once per owner per session | — | ⚑AO72 |
| H12 | PostToolUse Edit\|Write\|MultiEdit on a design `.md` (`ydoc hook lint`) | lint that file and the rules across its design; at most 10 lines of `additionalContext` | < 150 ms | ⚑AO75 |

Verified live on 2.1.334 (`build/ao-p1*.md`):
- H1, H2 and H10 change what the model sees.
- H5 deny blocked a subagent's write outside its boundary.
- H6's card reached the owner.
- H12's lines made the model add its new ⚑ row to Now in the same turn.
- PreToolUse payloads inside a subagent carry `agent_id` and `agent_type`.
- `omitClaudeMd` drops the user and the project `CLAUDE.md`.

Not verified live:
- H3's deny, H3md and H4's removal: no live run read a big file whole or got noise.
- H7: no edit task.
- H11: callers delegated first.
- `updatedToolOutput` on a Grep result.
- `if` with `timeout N dotnet …` and `dotnet` inside `$( )`.

## 5. Measurement

1. **Offline replay, no model tokens.** Real calls from the baseline (30 grep/sed sequences, 20 big reads, 22 failing
   builds or tests) go through the new tool on the same input: characters before and after, and whether the answer is
   still there.
2. **Headless A/B, bounded.** The same small task with and without the prototype (`claude -p` on the desktop build
   with `--settings` or `--plugin-dir`), a few runs per prototype: tokens, turns, result (⚑AO17). A run proves a hook only
   when its stream shows the hook's output.
3. **Two weeks of normal work** after AO-P2, against §1.

Results of AO-P1 are in [03](03-ao-p1-report.md); harnesses for regression checks are in `YFex.AgentKit/experiments/p1a`,
`p1b`, `p1c` and `p1e`. The telemetry stays invisible to working agents (⚑AT22): no agent definition, hook output, skill
or card names it.
