# Brief: ao-p1d-poc1-navigation-live

Goal: Prove in live Claude sessions that `ycs` and the read/search hooks get used and save context, or show why not.
Where: YFex.AgentKit `src/Ycs`, `experiments/p1a`; branch main
Load: skills yfex-csharp, yfex-doc-format
Read: briefs/shared.md (both parts); 03 §3, §6.4, §7, §8; your `build/ao-p1a.md` (⚑AO38, §5)
Context:
- Your live pair 3 used the built-in Grep tool and ranged Reads; no hook watched them, so `ycs` was never reached.
- Claude Code docs say PostToolUse `updatedToolOutput` works for built-in tools; the Grep tool's output shape is not yet known.
- PoC-4 (a parallel session) will replace H3's Markdown branch with `ydoc`; PoC-3 works on owner agents.
Do:
1. ⚑AO38 — PreToolUse hook on the built-in Grep tool: an identifier pattern on `*.cs` (or `type: cs`) is answered once per pattern with `ycs refs`/`ycs def` output as the deny reason; text patterns pass. H4's noise filter also on Grep output (PostToolUse, find the output shape first).
2. A switch (argument or environment variable) that turns off H3's Markdown branch, for PoC-4.
3. Concurrency: two sessions' worth of `ycs` processes building and reading the same repository index at once (atomic rename, no corrupt TSV, timings).
4. Live: at most 4 headless runs on the desktop build, two navigation tasks (one "find and explain", one "read a big file's part"), arms with and without the hooks; prove each hook fired from the stream.
Decide: take-recommendation for ⚑AO60–AO64, recorded as `taken` in the new entry of `build/ao-p1a.md`; ask for anything else
Don't touch: per shared.md
Commit: none; push: no
Done when: the new log entry shows, per hook, fired yes/no in a live run, `ycs` calls made by the model, and tokens/turns per arm; the Grep output shape is recorded
Verify: stream excerpts that show each hook's output in the model's context
Report: first line = hooks proven live (n of 5) and the token change per arm; then not verified, decisions taken
