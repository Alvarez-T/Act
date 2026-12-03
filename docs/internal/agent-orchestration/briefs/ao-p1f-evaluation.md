# Brief: AO-P1f — do the tools earn their place?

- Goal: an independent, skeptical verdict on every AO-P1 tool, hook and the owner agents: does each make sense, does it
  give the model better ecosystem context, and does it reduce tokens and rounds (turns) — net of its own costs.
- Where: design `YFex/docs/internal/agent-orchestration`; code and harnesses in `C:\Dev\YFex\YFex.AgentKit`
  (`src/`, `plugin/`, `experiments/p1a|p1b|p1c|p1e`, their `results/` and stream `.jsonl` files).
- Load: skill `yfex-doc-format` (log entry, ⚑ rows, the new part file).
- Read: [03](../03-ao-p1-report.md) whole (the claims to test); [02](../02-tools-and-hooks.md) §1 and §4; [01](../01-boundaries.md)
  §4, §5, §7; the top entry of each `build/ao-p1a.md`, `ao-p1b.md`, `ao-p1c.md`, `ao-p1e.md` and their method sections
  as needed; [04](../04-markdown-lint.md) only for `ydoc lint`.
- Context:
  - Every number in 03 comes from the sessions that built the tools. Most live results are n = 1 per arm, mostly sonnet,
    run with `claude -p` on the desktop build 2.1.334; real sessions run Opus, interactive, long.
  - Known weak spots to test, not to accept: `ycs` never called by the model (0 in 3 hooked runs) and H10's answer was
    larger than the Grep it replaced; the build saving (−20% turns, −35% cost) is one pair on a failure picked to show it;
    owners cost 1.9–3.2× per question while cutting the caller's context 27–73%; B''s 3/3 summons changed model and cues
    together; `ydoc` was never called by a model; H3/H3md/H4/H7/H11 never had a live case.
  - Cost model of 01 §7: a tool result is re-read on every later turn until compaction, so its cost is about
    size × remaining turns; always-on costs (13 descriptions ≈ 1.4k tokens, the H1 card, hook process time per call)
    are paid in every session. A saving measured in a 4–10-turn `-p` run is not the saving in a 100-turn session.
  - The baseline (02 §1) is 30 days of telemetry in the local AgentTelemetry store; it may be queried for this
    evaluation, but no tool, hook, card or agent definition may name it (⚑AT22).
- Do:
  1. Recompute the headline numbers of 03 from the raw streams and results files (tokens, turns, cost per run, hook
     outputs). Note every number that does not reproduce.
  2. For each component (`ycs` + H10, H3/H3b, H4, H7, `ybuild`/`ytest` + H2, the build lock, the 13 owners + H1/H5/H6/H9/
     H11, `ycard`, `ydoc`, `ydoc lint` + H12, H3md), judge three questions separately: makes sense (does it solve a real,
     frequent problem in the telemetry?), ecosystem context (does the model end with more correct cross-boundary
     knowledge?), tokens and rounds (net, at real session length, including its always-on cost). Say how strong the
     evidence is: measured live, offline only, or inferred.
  3. Project each saving to a real session: take the telemetry's distribution of session length and of how often the
     triggering situation occurs (e.g. failing builds whose error a filter cuts, identifier greps on C#, cross-boundary
     questions), and estimate tokens and turns per average session, with the always-on cost subtracted.
  4. Where a verdict hinges on an unmeasured point, run a bounded measurement: at most 8 headless runs in total on the
     desktop build (`claude -p`, prompts and rubrics fixed before the first run, streams with `--include-hook-events`).
     Priorities: an Opus caller with cues off on one PoC-3 task (attributes the 3/3); an Opus pair on one navigation task
     with and without H10 (does the saving exist for Opus?); a longer task (20+ turns) for one of the two, to test the
     size × remaining-turns effect. Builds only in copies under `C:/Temp`.
  5. Write the verdict per component: keep / change (what) / drop, with the confidence and the number it rests on.
- Decide: what to measure in step 4 within the 8 runs, and how to estimate the projection of step 3; record each as a
  taken row ⚑AO95–AO104 in your build log. Leave to the user: dropping a component, and anything that changes ⚑AO1–AO4.
- Don't touch: `src/`, `plugin/` and the existing `experiments/` folders of YFex.AgentKit (create `experiments/p1f`);
  01, 02, 03, decisions.md and README of the design (the coordinator merges); the user's Claude configuration; other
  repositories.
- Commit: nothing.
- Done when: a new part `05-evaluation.md` in the design answers the three questions per component in one table, with
  the projection per average session and the verdict; the build log `build/ao-p1f.md` holds the method, the recomputed
  numbers, the runs (session ids, tokens, turns, cost) and the taken rows; `ydoc lint` on the design reports nothing in
  those two files.
- Verify: every number in 05 cites a stream, a results file or a telemetry query (kept in `experiments/p1f`); a reader
  can re-run the projection script.
- Report: at most 25 lines: the verdict table in short (component → keep/change/drop, net tokens and turns per session,
  confidence), the numbers of 03 that did not reproduce, the runs used, what is still unproven.
