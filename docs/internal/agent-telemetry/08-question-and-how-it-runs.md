# 08 — Question, picture and how it runs

Project kind: **developer tool**: [all-projects](../../agent/rules/all-projects.md) rules apply; infrastructure rules apply only to
the YFex library code it calls. Audience: the user, then the session that builds it. Read the README, then this file, then
[05](05-tool-cli-and-libraries.md) for the tool and [07](07-analysis-catalogue.md) for what it answers.

## 1. The question

Which skills, rules and docs do AI coding agents read in `C:\Dev\YFex`, when, for which question and for what purpose, and how do
docs reads compare with code reads? The user wants data to analyse later. The measurement must not influence the agent: no tokens in its
context, no change to its answers.

Added 2026-11-13, same constraint: **in which workspace** (more than one root, separated in the store so every report can filter by
it), **which tools and MCP servers** the agents use, with which commands and parameters, and **how many tokens** that costs — reported
by the transcripts where they carry the numbers, estimated from sizes where they do not.

## 2. Answer in one picture

```
 Claude Code session (main + subagents)          nothing printed, nothing added to context
   │ writes its transcript as it works  ──►  ~/.claude/projects/C--Dev-YFex/<session>.jsonl (+ subagents/*.jsonl, custom-title)
   │ end of each turn: async Stop / SubagentStop / SessionEnd hook ─► $YFEX_AGENT_TELEMETRY_HOME/agentReads.exe hook  (exit 0, no output)
   ▼
 agentReads.exe  (project YFex.AgentTelemetry, this PC only; CLI commands are Cqrs messages)
   parse records → accesses (Read/Grep/Glob, shell cat/sed/grep, auto-loaded CLAUDE.md/AGENTS.md, skills, attached files)
   who: you / you named it / agent chose it / Claude Code loaded it / another session          (02 §6)
   classify path → repo + category (skill, rule, routing, design, public doc, other .md, code, build, config)
   attach question, plan step, call description, nearby text; scrub (YFex.Privacy TextScrubber)
   ─► %LOCALAPPDATA%\YFex\agent-telemetry\reads.db  (SQLite through YFex.Data: star schema, roll-ups, FTS)   (06)
   ▼
 agentReads report coverage | funnel | docs-vs-code | sections | links | … [filters]   ·   agentReads check (YFex.Rules)   (07)
```

- **Token cost for the agent: 0.** Transcripts are written anyway; the hooks print nothing (plain stdout of `UserPromptSubmit` and
  `SessionStart` would enter the context, so they are not used). Asking the agent for its purpose would cost 0.2–5 k tokens per session
  and change what is measured ([01 §2](01-sources-and-token-cost.md), option C).
- **Backfill on day one:** the 94 transcripts on disk (2026-11-12) are ingested first.
- **Purpose** comes from evidence that already exists: the question, the plan step, the Bash/Agent `description` (75 % of shell calls
  carry one) and the text before the call. What cannot be known is listed in [02 §5](02-events-classification-and-purpose.md).
- **You vs the agent:** each access gets an initiator, and your own prompts, approvals, answers and outside edits go to a separate
  `user_action` table ([02 §6](02-events-classification-and-purpose.md)).
- **Shell reads matter most:** about 95 % of reads go through Bash `cat`/`sed`/`grep`, not the `Read` tool, so command lines are parsed.

## 3. How it runs: hooks, not a skill or a tool

Claude never calls anything. A skill or an MCP tool would put its description in every session's context (tokens) and record only what
Claude decides to call, which is the behaviour under study. Instead the Claude Code **harness** runs a command at the end of each turn;
Claude does not see it run.

```jsonc
// ~/.claude/settings.json (registered 2026-11-12) — the harness pipes the hook input JSON to stdin; on Windows Git Bash runs the command
"hooks": {
  "Stop":         [{ "hooks": [{ "type": "command", "command": "\"${YFEX_AGENT_TELEMETRY_HOME:-C:/Dev/Scripts/Exe/agent-telemetry}/agentReads.exe\" hook", "async": true }] }],
  "SubagentStop": [ … same … ],
  "SessionEnd":   [ … same … ]
}
```

`agentReads hook` reads `transcript_path` (or `agent_transcript_path`) from stdin, re-parses that transcript when it changed (log
2026-11-12 AT-P1), writes nothing to stdout or stderr and exits 0; failures go to the tool log, which `agentReads status` shows. The
user runs `agentReads ingest --all` once for the backlog and `agentReads report …` to analyse.
`YFEX_AGENT_TELEMETRY_HOME` is the release folder (e.g. `C:\Dev\Scripts\Exe\agent-telemetry`); `C:\Dev\Scripts\Exe\agentReads.bat`
puts the command on PATH ([05 §1](05-tool-cli-and-libraries.md)).

## 4. Phase order and later work

Tests and AOT checks come at the end of each phase (all-projects: tests last unless asked).

The order is AT-P4 → AT-P5 → AT-P3, because both AT-P4 and AT-P5 change the schema that AT-P3's checks and reports read. AT-P4 and
AT-P5 are each one schema version and one ingest change; AT-P3's expectation situations and `--where` schema then see the new columns
once, instead of being written twice.

Later, not yet a phase: an atlas view or another UI (⚑AT18); per-tool hooks if the transcript format breaks; capabilities (⚑AT30).

## 5. Traps

- **A view belongs to the schema version that created it** (2026-11-13). Changing an applied version's view text does nothing to a store
  that already applied it: `report sessions` failed with `no such column: r.session_workspace` on the real store while a rebuilt store
  worked. Schema **v6** drops and recreates all views from their current text, which heals an old store on its next command. Any later
  view change needs a new version like it (`ReadsSchema.cs` comment). A bad SQL column now prints one line (exit 2), not a .NET stack trace.
- **Do not read `reads.db` with `sqlite3 … mode=ro`**: it can show stale content because the WAL is not applied. Query through
  `agentReads sql`.
- **The test host hangs after all tests pass** (pre-existing): run `dotnet test` with `--blame-hang-timeout`.
