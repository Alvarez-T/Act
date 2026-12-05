# YFex.Cryptography — Questions

## K-Q1 · 2026-12-04 · K-P5c

Question: K-P5b (Linux) and K-P5c (Apple) were written and compiled but never passed a run on their OS; the migration records them as building. Is that right?
Options:
1. (recommended) keep building until the 14 §8 checklist passes on the OS
2. mark them built (code complete, verification pending)
Answer:

## K-Q2 · 2026-12-04 · K-P1b

Question: Were K-P1b (Web.Data sealed secrets) and K-P1d (Payment fingerprint) committed and pushed? Their files were not found in the origin/main checked during the migration, so they stay built.
Options:
1. (recommended) keep built until someone finds the commits
2. mark them dropped (superseded by later rewrites)
Answer:

## K-Q3 · 2026-12-04 · ⚑K24

Question: Web.Data tenants with their own key lifecycle?
Options:
1. (recommended) the derived per-tenant key is enough at launch; `ScopedKeyRings.CreateDedicatedRingAsync` gives one tenant its own ring on demand
2. build per-tenant key lifecycle for launch (was 12 §4 question 4)
Read: 12 §4, 10 §6
Answer:
