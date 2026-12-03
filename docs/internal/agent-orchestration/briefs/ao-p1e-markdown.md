# Brief: ao-p1e-markdown

Goal: Make the doc-format skill, the Markdown tools and the hooks say the same thing, with Markdown lints that work like unit tests, so agents reach the exact section or row by id and line.
Where: YFex.AgentKit `src/YDoc`, `experiments/p1e`; branch main
Load: skills yfex-doc-format, yfex-csharp
Read: briefs/shared.md (both parts); 03 §6.3, §7, §8; `~/.claude/skills/yfex-doc-format/SKILL.md` and `reference/` (templates, indexer-spec, validation); `src/YDoc` (reader, row finder); `src/Ycs/Hooks.cs` H3 Markdown branch (read only)
Context:
- The user's words: "we need to guarantee that in our ecosystem has the instructions to use with line, header and make usage of the tools of Markdown to indexing/linking to content directly in the right place. So our plan designer skill should be consistent of what our tools are generating … with the power of combination with our skill rules, tools and even 'unit tests' for markdown files to check if its consistent in our patterns and standards."
- The indexer spec already defines a lint for every element; nothing runs it. 34 of 38 designs predate the format.
- H3 today returns `line: # heading` for a big `.md`: no spans, no `§` ids. PoC-1 adds a switch that turns that branch off so yours can replace it.
- The skill lives only in `~/.claude/skills` (open question ⚑DF1); do not edit it: draft changes as a file.
Do:
1. `ydoc lint [path]`: the indexer-spec lints as checks with `path:line: rule-id message`, exit code for CI; a golden test that the skill's templates and example pass; a report of today's violations per design (counts by rule).
2. `ydoc <design> <NN §n>` (and `README#now`, `log <date> <subject>`): print one section with its line span, as the reference table of templates §10 writes them.
3. `ydoc hook h3md`: for a design file, the outline in doc-format ids with line spans and the matching `ydoc` command; for other `.md`, headings with spans.
4. `ydoc hook lint`: PostToolUse on Edit/Write of a design file; lint that file only; `additionalContext` on violations.
5. Draft `experiments/p1e/skill-tools-section.md`: the "Tools" section and any rule changes the skill needs so its rules, the tools' output and the lints agree.
6. At most 2 live runs: one task that cites a section reference and a ⚑ id; prove the model used `ydoc` or the H3 outline to go straight to it.
Decide: take-recommendation for ⚑AO75–AO84, recorded as `taken` in `build/ao-p1e.md`; ask for anything that changes the format itself
Don't touch: per shared.md; `~/.claude/skills`; design files (lint reads them, never fixes them)
Commit: none; push: no
Done when: `ydoc lint` runs over every design root and the templates pass it; section references resolve; both hooks tested offline and once live; the skill draft exists
Verify: lint output on 3 designs (one new-format, two old); latency of both hooks
Report: first line = violations found (designs, rules) and whether the live run went straight to the cited section; then not verified, decisions taken, proposed skill changes
