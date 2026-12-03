# Brief: ao-p1d-poc3-delegation

Goal: Find out whether an owner agent, once called, answers a cross-boundary question better or with less caller context, and which cue makes callers call it.
Where: YFex.AgentKit `plugin/`, `src/YCard`, `experiments/p1c`; branch main
Load: skills yfex-doc-format, yfex-csharp
Read: briefs/shared.md (both parts); 01 §4–§5; 03 §5, §6.1, §6.5, §7, §8; your `build/ao-p1c.md` (runs, proposed edits 9–10)
Context:
- AO-P1c: owners were summoned in 0 of 3 crossings with a sonnet caller; whether an owner answers better was never measured, and that is the premise of the design.
- Real sessions run Opus 5.5; delegation behaviour may differ by model.
- `src/YDoc` now belongs to PoC-4 (a parallel session).
Do:
1. Arm C on the same three tasks and rubrics: the prompt tells the caller to ask the owner agent first. Record the owner's answer, its tokens, the caller's tokens and the rubric score. This is the premise test.
2. Arm B': H9 on, an H1 line that is an instruction ("before reading another boundary's designs or ⚑ rows, call its owner"), and a warn-only read hint on the first Read/Grep into another boundary's design folder. Opus as caller.
3. Budget: at most 6 runs; choose which task/arm pairs give the most information and say why.
4. Scope check for the user's question 03 §6.1: H1, H5, H6, H9 with `cwd` and files under `C:\Dev\Verion` (offline payloads) do nothing.
Decide: take-recommendation for ⚑AO70–AO74, recorded as `taken` in the new entry of `build/ao-p1c.md`; ask for any change to ⚑AO1
Don't touch: per shared.md; `src/YDoc`
Commit: none; push: no
Done when: the new log entry has arm C results (owner answer quality and tokens against arms A and B), arm B' summoned yes/no per task, and the Verion check
Verify: stream excerpts showing the owner call and the H6 card inside it
Report: first line = does an owner answer better (rubric, tokens) and does B' summon it (n of tasks); then not verified, decisions taken
