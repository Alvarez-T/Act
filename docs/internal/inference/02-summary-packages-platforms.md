# 02 — Summary, packages and platforms

## 1. In one paragraph

Several libraries need the same small thing from AI: give it a text or a JSON *state* and a **closed question** (yes/no, one
of these options, a score on these levels, or "where in this text are names / health terms"), and get back **probabilities**,
not prose. Today they ask chat models for free text and parse it (`AiDecisionTrigger` checks `StartsWith("yes")`,
`AiSemanticWorm` asks for "one short word"). The new *decision models* (Jev, Microsoft-Decision-1.1 and open ones such as
GLiNER2.5-Decide, JevK5 and AnyJev) answer exactly this shape. YFex.Inference gives one provider-neutral contract with three
kinds of provider: **rules only** (always present, deterministic), **local** (in-process ONNX), and **remote** (decision APIs,
a self-hosted model server, or a chat agent as the last fallback). It **abstains** when nothing may or can answer, so every
consumer works without a model. A judgment is **evidence**: YFex.Rules and the app decide.

```csharp
// (sketch)
services.AddYFexInference(i => i
    .Rules<ColumnShapeJudge>()                               // deterministic first
    .Onnx("gliner2.5-multi-decide", ModelFile.Verified(path, sha256))   // local, optional package
    .Http("microsoft-decision", web => web.Endpoint("foundry")) // remote, optional, per-tenant policy
    .Policy(InferencePurpose.DataCatalogue, p => p.LocalOnly().Deadline(TimeSpan.FromMilliseconds(500))));

JudgmentResult r = await judge.JudgeAsync(new(InferenceInput.Text(note), [new YesNoQuestion("personal", "Does it name a person?")],
                                              InferencePurpose.DataCatalogue), ct);
if (r.Outcome is InferenceOutcome.Answered && r.Get("personal").Yes >= 0.7) { … }    // Abstained → the rules-only path
```

## 2. Package map

Proposed (⚑IF2). Outside libraries per package: README#ecosystem-fit.

```
 YFex.Inference.Public      contracts and passive data: JudgmentQuestion union (YesNo, Choice, Score), Distribution,       → core
                            Judgment, JudgmentResult, InferenceOutcome, SpanLabel, FoundSpan, IJudge, ISpanFinder, IEmbedder,
                            InferenceInput, InferencePurpose, ModelId + version; no runtime packages
 YFex.Inference             router (rules → local → remote per policy), abstain, deadlines (Resilience), session cache        → .Public,
                            (Persistence ICache), input guard seam, Diagnostics probes, rules-only providers                    Resilience, Persistence
 YFex.Inference.Onnx        local encoder models (decision heads, span finders, embedders, rerankers) through ONNX Runtime    third-party (⚑IF25)
 YFex.Inference.Http        remote `state + questions` decision APIs (Jev, Microsoft Foundry, self-hosted OpenJev/AnyJev),    → YFex.Web
                            OpenAI-compatible local servers (llama.cpp) for GGUF models
 YFex.Inference.ChatModels  adapters: IAiAgent / IChatClient as an uncalibrated last-resort judge; IEmbedder ↔                → MEAI.Abstractions
                            IEmbeddingGenerator<string, Embedding<float>> (⚑IF20, ⚑IF27)
 bridges (named for the bridge, owned per ⚑SK23 / atlas F25):
   YFex.Privacy.Inference   PrivacyTextScanner (scrubber ∪ model spans), the remote-input guard from AiDataPolicy (⚑IF3, ⚑IF4)
   YFex.Search.Inference    intent signals, catalog embeddings, rerank stage (⚑SK45–SK53)
```

## 3. Per-OS differences

- ONNX Runtime ships native libraries per RID; macOS x64 and Alpine (musl) support must be verified in IF-P0. Android needs
  its own ONNX Runtime package (later).
- Model files are large (0.3–2 GB); install location and read-only permissions per OS follow YFex.Installer.
- Main and `.Http` packages have no OS code.

## 4. Recorded in the other plans

Each mirror row points back here; its state lives in the owner's design.

| Plan | Rows | Inference rows |
|---|---|---|
| [search-capabilities](../search-capabilities/README.md) | ⚑SK45–SK54 | ⚑IF5, ⚑IF43 |
| [privacy](../privacy/README.md) | ⚑P26–P29 | ⚑IF3, ⚑IF4, ⚑IF41, ⚑IF6 |
| [forms](../forms/README.md) | ⚑FM51, ⚑FM52 | ⚑IF8, ⚑IF35, ⚑IF40 |
| [files](../files/README.md) | ⚑F23 | ⚑IF9 |
| [logging](../logging/README.md) | ⚑L22, ⚑L23 | ⚑IF19, ⚑IF42 |
| [notifications](../notifications/README.md) | ⚑N30 | ⚑IF36 |
| [audit](../audit/README.md) | ⚑A32 | ⚑IF12 |
| [validation (Rules)](../validation/README.md) | ⚑D39 | ⚑IF11 |
| [offline](../offline/README.md), [hosting](../hosting/README.md) | ⚑O33, ⚑H23 | ⚑IF18 |
| [installations](../installations/README.md), [installer](../installer/README.md), [cryptography](../cryptography/README.md) | ⚑I45, installer IN9, ⚑K20 | ⚑IF17 |
| [studio (was composer)](../studio/README.md) | studio C6 | ⚑IF22 |
| YFex.UI [avalonia-components-plan](../../../../YFex.UI/docs/plans/avalonia-components-plan.md) | ⚑UI116 | ⚑IF35 |
| YFex.Automation [06-ai-agents](../../../../YFex.Automation/docs/06-ai-agents.md), [07-triggers](../../../../YFex.Automation/docs/07-triggers-hosting-record.md) | pending notes | ⚑IF7, ⚑IF27 |
| YFex.DataMining [ARCHITECTURE](../../../../YFex.Data/docs/ARCHITECTURE.md) | pending note | ⚑IF6 |

Not recorded elsewhere: **YFex.Tenancy** (⚑IF16 only *uses* its built scoped settings; `tenancy/` is the Registry design),
**YFex.Security** (no design document; ⚑IF10 waits for one), **Resilience, Persistence, Web, Jobs** (used as built, no change
requested), **YFex.Profiling** (not a fit on purpose, ⚑IF31), and Fiscal / Finance / Farma (⚑IF39; no domain plan exists yet).
