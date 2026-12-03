# Brief: ao-p1a-navigation

Goal: Decide with measurements which code-navigation tools should be CLI, which need warm semantic state (MCP or daemon) and which go, and build the `ycs` CLI prototype plus read/search hooks that cut what agents spend on grep and sed.
Where: YFex.AgentKit (`src/Ycs`, `experiments/p1a`); RoselYn.MCP read, build and run only; branch main
Load: skills yfex-csharp, yfex-doc-format
Read: YFex/docs/internal/agent-orchestration/briefs/shared.md; README Now; 02 §1–§5; 01 §7; ⚑AO9, ⚑AO12, ⚑AO18, ⚑AO20; RoselYn.MCP sources (`RoselYn.Mcp/Tools`, `RoselYn.Core`, `RoselYn.Cli`); `C:\Dev\Scripts\lapisGen.cs` and `C:\Dev\Scripts\Scripts.lapis.md` (an existing outline format)
Context:
- The user's words: "my C:\Dev\YFex\RoselYn.MCP was a try to simplify how it can search object, types, get only what it needs, summaries, only methods, only the class structure without implementation details all to reduce tokens sent but it might be not good enough because we have also to think in terms of caching how claude cache and indexing things so most of tools in this roselynmcp is pointless, there are some useful tools there yes, but also can be turned into CLI … this is a task for a new session to check to decide cli or mcp for this use case".
- Real calls are in the telemetry store: `agentReads sql "<SELECT …>"` over view `tool_calls` (columns `tool`, `params` JSON with `command` or `file_path`, `result_chars`, `at` in ms; guard with `json_valid(params)`).
- RoselYn's server locks generator DLLs under `bin/` (`build-and-test`); measure it with builds sent to C:/Temp.
Do:
1. ⚑AO9 — for each of the 30 RoselYn tools: syntax-only or needs a compilation; cold load time and output size on YFex.Data and YFex.UI; what grep/sed sequence it replaces; verdict CLI / semantic (daemon or MCP) / drop. Table in the build log.
2. AO-P1a — build `ycs` (`def`, `outline`, `show`, `refs`, `api`) per 02 §2–§3: syntax-only, Native AOT, cached index (⚑AO20), grep-like output. Reuse RoselYn.Core or lapisGen code where it fits.
3. Replay 30 real grep/sed sequences and 20 whole reads of big `.cs` files from the last 30 days through `ycs`: characters before and after, answer still present yes/no.
4. Hooks H3, H4 and H7 (02 §4) as prototypes in `experiments/p1a/settings.json`; measure their latency; at most 3 headless pairs on one navigation task (with and without the hooks): tokens, turns, result.
5. If the semantic share of step 1 is worth keeping, sketch the shape (daemon behind `ycs` or a trimmed MCP) with its measured warm/cold numbers; do not build it.
Decide: take-recommendation for ⚑AO9, ⚑AO12, ⚑AO20 and new ⚑AO30–AO39, recorded as `taken` in `build/ao-p1a.md`; ask for anything else
Don't touch: per shared.md; RoselYn.MCP sources; the folders of AO-P1b and AO-P1c
Commit: none; push: no
Done when: the per-tool verdict table, the replay table and the hook latencies are in `build/ao-p1a.md`; `ycs` publishes AOT and answers its five commands on YFex.Data and YFex.UI
Verify: `ycs` cold and warm timings on YFex.UI (the largest repository); every replayed answer checked by hand for 5 samples
Report: first line = the CLI / semantic / drop split in numbers and the replay saving in %; then headless numbers, not verified, decisions taken, proposed edits to 02 and ⚑AO18
