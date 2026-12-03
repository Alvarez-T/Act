# Brief: ao-p1b-build

Goal: Build `ybuild` / `ytest` and the PreToolUse rewrite hook, and prove on real failures that they show every error, with its place and cause, in fewer characters and fewer turns than the agents' own grep/tail pipelines.
Where: YFex.AgentKit (`src/YBuild`, `experiments/p1b`); other repositories read-only, built to C:/Temp; branch main
Load: skills yfex-csharp, yfex-doc-format
Read: YFex/docs/internal/agent-orchestration/briefs/shared.md; README Now; 02 §1–§5; ⚑AO10, ⚑AO11, ⚑AO15; `YFex/docs/agent/rules/build-and-test.md`
Context:
- The user's words: "claude send dotnet build command in cli which returns the default dotnet plenty errors and a lot of unnecessary data, unless claude already handle well errors that he already known, this could be a very shortened straightforward error message instructing where, what."
- Baseline (02 §1): 2,154 builds (avg 875 chars) and 2,078 test runs (avg 732) in 30 days, 98.6% already piped through grep/tail/head. Expect the win in correctness and turns, not size; find out whether that holds.
- Real commands are in the telemetry store: `agentReads sql` over view `tool_calls` (`params` JSON `command`, `result_chars`, `ok`, `at` in ms, `session_id`, `seq`).
- Typical shapes: `cd X && timeout 600 dotnet build <proj> --artifacts-path … 2>&1 | grep -E "error|Warn" | head`, `dotnet test --filter … 2>&1 | tail -30`, loops over several runs.
Do:
1. Measure first: from telemetry, how often a build or test of the same project is re-run within 3 calls with no edit between (the filter hid what was needed), and which filters agents use.
2. `ybuild`: takes `dotnet build` arguments; output per 02 §3 (errors deduplicated across target frameworks, source line, warnings counted, `--warnings` to list them, log path at the end, real exit code); absorbs the traps of `build-and-test` (artifacts path for generator locks, `-nodeReuse:false`, NU1301 fallback hint, `build-server shutdown` hint on locked files).
3. `ytest`: counts, then failed tests with assertion and first user-code frame, result-file path; works with the test platforms these repositories use.
4. H2 (02 §4): rewrites `[cd X &&] [timeout N] dotnet build|test ARGS [2>&1] [| grep|tail|head …]` to the same through `ybuild` / `ytest`; anything else untouched. Measure the cost per Bash call with and without the `if` filter, and whether `if` matches after `cd … &&`.
5. Replay: 20 failing builds and tests in copies under C:/Temp (compile errors across 2–3 repositories, a multi-target project, a source-generator project, failing tests): the agents' typical pipelines vs `ybuild` / `ytest`: characters, every error present yes/no.
6. At most 3 headless pairs of a fix-the-build task, with and without H2: tokens, turns, result.
Decide: take-recommendation for ⚑AO10, ⚑AO11, ⚑AO15 and new ⚑AO40–AO49, recorded as `taken` in `build/ao-p1b.md`; ask for anything else
Don't touch: per shared.md; sources of other repositories (inject errors only in copies under C:/Temp); the folders of AO-P1a and AO-P1c
Commit: none; push: no
Done when: the re-run measurement, the replay table (0 errors lost) and the hook latency are in `build/ao-p1b.md`; `ybuild` and `ytest` publish AOT
Verify: replay on at least one multi-target and one generator project; hook latency over 100 Bash calls
Report: first line = errors lost (must be 0), characters saved in %, turns saved in the headless pairs; then not verified, decisions taken, proposed edits to 02
