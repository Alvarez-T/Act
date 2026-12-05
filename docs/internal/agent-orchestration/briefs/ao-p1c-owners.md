# Brief: ao-p1c-owners

Goal: Write the owner and role agents, the boundary map, `ycard`, `ydoc` and the routing hooks as a plugin prototype, and test on real cross-boundary tasks whether the right owner gets summoned and whether the caller ends up with better answers for less context.
Where: YFex.AgentKit (`plugin/`, `src/YCard`, `src/YDoc`, `experiments/p1c`); YFex/docs/atlas read-only; branch main
Load: skills yfex-doc-format, yfex-csharp; the `claude-code-guide` agent for any frontmatter or hook question
Read: YFex/docs/internal/agent-orchestration/briefs/shared.md; README Now; 01 §1–§7; 02 §3 (`ycard`, `ydoc`), §4 (H1, H5, H6, H9); ⚑AO1–AO7, ⚑AO13, ⚑AO14, ⚑AO16, ⚑AO19; `YFex/docs/atlas/atlas.generated.json`; `YFex/docs/internal/agent-rules/README.md` §1–§2; `~/.claude/skills/yfex-doc-format/reference/indexer-spec.md`
Context:
- The user's words: "when agent are working on some of the projects and needs something from other project, maybe its better a subagent with clean session to answer properly or edit or even create plan properly because it knows more what it is responsible of. But not just agent for each project no … like if we are creating a solution/project architecture, its the same way I need to separate agents logically, by boundaries, by responsibilities, one agent may be responsible for group of projects."
- Verified 2026-12-03: frontmatter `name`, `description`, `tools`, `disallowedTools`, `model`, `effort`, `skills` (content preloaded), `memory` (user, project, local), `omitClaudeMd`, `isolation`, `maxTurns`; plugin agents ignore `hooks`, `mcpServers`, `permissionMode`, `initialPrompt`; project `.claude/agents` are found only up to the repository root; SubagentStart can add context; plugin `bin/` is on the Bash PATH; `${CLAUDE_PLUGIN_ROOT}` works in hook commands.
- Not verified: `agent_type` in a subagent's PreToolUse payload (H5 needs it); plugin agents resolving user-level skills by name; whether `omitClaudeMd` also drops `~/.claude/CLAUDE.md`.
- Until ⚑AO2 is answered, write the map as `experiments/p1c/boundaries.json` generated from the atlas plus the 01 §2 table; do not edit `atlas.json`.
Do:
1. Verify the three unknowns with a minimal plugin and `claude -p --plugin-dir`.
2. ⚑AO1, ⚑AO4 — 10 owner and 3 role definitions in `plugin/agents/` per 01 §6: one shared body block, a short boundary block, descriptions that name repositories and questions.
3. `ycard` (≤ 1.5 KB per owner, from the map, each design README's Status line and `## Now`, the repositories' `AGENTS.md` paths) and `ydoc` (a ⚑ row, a phase row, a design's Status and Now, by the indexer spec), both AOT.
4. Hooks H1, H5 (warn mode), H6 and H9 (off by default) in `experiments/p1c/`.
5. Before any run, write a rubric for each task. Then 3 real crossings, with and without the plugin, at most 6 headless runs: a YFex.UI task that needs Localization's intent; a Jobs task that needs a Persistence change; a Fiscal task that needs a Web client. Record: owner summoned yes/no, caller tokens, total tokens, rubric score.
6. Measure each card's size against the 25k working-set budget of 01 §1 item 3; say whether `yfex-ui` needs the split of 01 §2.
Decide: take-recommendation for ⚑AO5, ⚑AO6, ⚑AO7, ⚑AO13, ⚑AO14 and new ⚑AO50–AO59, recorded as `taken` in `build/ao-p1c.md`; ask before moving more than one repository between boundaries (⚑AO1)
Don't touch: per shared.md; `atlas.json`; the folders of AO-P1a and AO-P1b
Commit: none; push: no
Done when: 13 definitions load in `claude -p --plugin-dir` (listed as agents); `ycard` and `ydoc` publish AOT; the three unknowns are answered; the runs table is in `build/ao-p1c.md`
Verify: each owner card printed and sized; H5 tried on an edit inside and outside the home boundary; H6 visible in a subagent transcript
Report: first line = owners summoned in N of 3 crossings and caller-token change in %; then the unknowns' answers, not verified, decisions taken, proposed edits to 01 and 02
