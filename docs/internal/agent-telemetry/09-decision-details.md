# 09 — Decision details

The full text of the decision rows that are longer than a row may be; `decisions.md` holds the short form and cites
the section here.

## 1. ⚑AT32 How workspaces are configured

Decision: `workspaces.json` in the data folder: `[{ "name": "YFex", "root": "C:\\Dev\\YFex", "enabled": true }, ...]`, validated (unique names, root exists). `YFEX_AGENT_TELEMETRY_WORKSPACE` keeps working as a single-root override for tests and one-off runs; with neither, the default stays `C:\Dev\YFex`. `agentReads workspace list / add <name> <root> / remove / rename` edits the file. With ⚑AT33 (sessions outside every root are dropped) this file is the only thing deciding what is measured, so `workspace add` reports how many transcripts on disk it would now bring in, and `status` reports what is being dropped

Alternatives: a repeatable `--workspace-root` flag only (nothing stored, every command repeats it); roots inferred from the transcript folders (no names, no control)

## 2. ⚑AT33 Sessions outside every workspace

Decision: **keep dropping them** (user): only a session whose first `cwd` is under a configured root is stored, so nothing from an unlisted project enters the store. There is no `(outside)` workspace. The remedy for a missing session is to configure its root (⚑AT32), so the loss must be **visible**: `ingest` already counts the dropped transcripts, and `status` adds how many sessions were dropped and from which top-level folders, with the hint to add it as a workspace

Alternatives: store them as `(outside)` and filter (proposed; rejected: other projects' prompts would enter the store); store them without text (a third storage mode)

## 3. ⚑AT36 Migration of the existing store

Decision: **force a full rebuild** (user): schema v3 adds the columns empty and `rebuild` fills them by re-ingesting every transcript still on disk, so the ingester is the only code that ever assigns a workspace. The `workspace` column still prints in a report only when the filter spans more than one. Cost: a stored session whose transcript has aged out is lost — checked before deciding, a rebuild on 2026-11-13 lost nothing (277 transcripts, 206 sessions, 52 104 accesses before and after), and `rebuild` keeps `reads.db.before-rebuild` and refuses without `--yes` when sessions would be lost

Alternatives: an in-place migration by path (proposed; rejected: a second code path assigning workspaces); a new database (loses the history)

## 4. ⚑AT37 Tool-call granularity

Decision: one `tool_call` row per `tool_use` block (tool, `at`, `seq`, `ok`, `denied`, `duration_ms`, `input_chars`, `result_chars`, `result_lines`, `error`), **and** a simplified layer on top (user): a view `tool_use_by_session` (one row per session × tool: calls, failures, denials, median duration, tokens) and a roll-up `rollup_tool_day` (day × tool × agent kind) so "which tools did I use, how often" is one cheap row per tool without touching the fact table. `report tools` prints the simplified shape by default and `--detail` drops to the call rows; `--failed` and `--denied` filter either level, and both carry through to the other reports ([07 §1](07-analysis-catalogue.md))

Alternatives: counts per tool per session **only** (no parameters, failures or sequence); one row per tool **result** (loses calls whose result never arrived)

## 5. ⚑AT39 Which parameters are stored

Decision: **everything in full** (user): the whole input object of every tool call, MCP included, stored as scrubbed JSON with no per-tool keep/redact list and no character cap, plus one `tool_param` row per top-level parameter so queries can group by name. Scrubbing still runs (⚑AT15: `<system-reminder>` blocks removed, `TextScrubber.Default`, profile paths as `~`), and ⚑AT48's name-based detector still matters because it is now the only thing standing between a `--password` argument and the store. Consequences the user accepted: MCP arguments are unbounded text from outside this PC (a fetched page, a mail body, a connection string), and the store grows faster — `forget` and `rebuild` already compact it

Alternatives: the per-tool keep/redact config (proposed); names and sizes only (loses "which commands")

## 6. ⚑AT42 Where real tokens come from

Decision: the transcripts already carry them: each `assistant` record's `message.usage` has `input_tokens`, `output_tokens`, `cache_creation_input_tokens`, `cache_read_input_tokens`, `output_tokens_details.thinking_tokens`, `service_tier` and `server_tool_use` counts, and the `api-request` record beside it has `model`, `effort` and `max_tokens`. One `turn` row per response, deduplicated by message id (as [01 §1](01-sources-and-token-cost.md) already does for the output-token figures). Still zero tokens for the agent: nothing is asked of it

Alternatives: ask the agent to report its usage (the observer effect, AT9/AT22); estimate everything from characters when the real numbers are in the file

## 7. ⚑AT44 Attributing a turn's tokens to tool calls and reads

Decision: a tool result's tokens are not billed separately, so exact attribution does not exist. Proportional allocation: inside one turn, split the reported `input + cache_creation` tokens across that turn's tool results by their `result_chars`, stored as `est_share_tokens` on `tool_call` and summed onto that call's accesses. Calibrated by the turn's real total, labelled an estimate everywhere

Alternatives: characters / 4 per read with no calibration (today's A8; drifts from the real bill); no attribution at all (the "which doc costs me most" question has no answer)

## 8. ⚑AT47 New reports

Decision: A18 `tools` (calls, failures, denials, duration, tokens per tool), A19 `mcp` (per server and tool), A20 `tokens` (per session, day, model, agent type; reported vs estimated), A21 `cost` (per question and session, only with `prices.json`), A22 `failures` (what fails or is refused, and after which command), A23 `commands` (top shell commands and MCP arguments by frequency and cost), A24 `estimates` (estimate error). Filters `--tool`, `--server`, `--surface`, `--workspace`

Alternatives: only `sql` for all of this (the user asked for reports); a dashboard (no UI, AT18)

## 9. ⚑AT50 Errors of the API itself

Decision: store every **API error** a session hit: the synthetic `assistant` record Claude Code writes with `isApiErrorMessage` (model `<synthetic>`), which A22 cannot see because no tool was called. One `api_error` row each (schema v7): kind (`error`: `rate_limit`, `server_error`, `authentication_failed`, …), HTTP status, detail code (`apiError` / `apiErrorType`, e.g. `usage_limit_reached`), limit type and reset time for usage limits, the model asked for, and the scrubbed message; session, agent and prompt like every fact. These records are **no longer stored as turns** (they were zero-token turns that inflated A20's turn counts). New report `api-errors`; `status` counts the last 7 days. Existing stores fill it through `ingest --force` (per-agent replace), no `rebuild`

Alternatives: leave them out (usage limits and outages stay invisible); keep them as turns with a flag (mixes a billed response with one that never ran)
