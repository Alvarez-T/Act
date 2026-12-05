# YFex.Cluster — Log

## 2026-12-04 · docs · built

- Built: converted to the yfex-doc-format layout (README, decisions.md, log.md). The old README's sections 1–5, related
  designs and open questions moved to 12; its decision table to decisions.md, with the full text of long rows in 13; its
  Status paragraph to the entries below. In 10, the requests to Offline + Installations, Hosting and Web moved from §2 to §6
  (section size limit), and the empty implementation log section was removed. Each phase's Needs lists the ⚑ rows its text in
  10 §4 relies on; the external dependencies of 10 §3 stay there in words.
- Decisions: ⚑CL8 recorded as `changed` (the user chose "option C", not the worker proposal as written; 13 §2)
- Not verified: no code exists; names of existing YFex code were last checked against source on 2026-11-11

## 2026-11-11 · docs · decided

- Built: design extended with ⚑CL27–CL33 at the user's request (priority by work class, configurable at runtime by the vendor
  orchestrator: [11](11-work-classes-priority-and-control.md)); multi-database, regions and backups are not Cluster's job: a
  separate design was started the same day ([databases-and-backups](../databases-and-backups/README.md), one cluster per
  region); the provisioning plan was written the same day ([provisioning](../provisioning/README.md)); "when you do not need a
  lease" agreed (05 §9); Resilience's bulkhead `PerScope` checked as built.
- Decisions: user decided ⚑CL1, ⚑CL2 as recommended; ⚑CL7 with timings configurable (default and per key); ⚑CL3 "both":
  `ClusterNodeId` per process start (correctness) + optional installation link (⚑CL4) for identity; ⚑CL4; ⚑CL5; ⚑CL6 opt-in,
  plus guidance for AI agents and docs so it is not forgotten; ⚑CL9; ⚑CL13; ⚑CL14 with heartbeat interval and gone-timeout
  configurable; changed ⚑CL8 (option C: Cluster workers for always-on loops, Jobs adopts Cluster leases for its scheduler and
  claims, a Jobs `[Singleton]` attribute on Cluster later). ⚑CL10, ⚑CL11, ⚑CL12, ⚑CL15, ⚑CL16, ⚑CL17 under discussion; the
  rest open.

## 2026-11-10 · docs · built

- Built: design written, docs only (no code, no repo), ⚑CL1–CL26. Origin: while planning YFex.Licensing LC-P3/P4 (central
  seats and the vendor service, built together, with a SQL adapter for multi-node centrals) we found that no YFex library
  coordinates several server processes: Audit plans a Postgres advisory lock for its sequencer, Jobs has a lease method that no
  store implements across servers, Authorization says "back it with a shared store" in a remark, Notifications ⚑N9 asks
  Resilience for a counter that "several central nodes count once". Each library solves its own piece, or does not. The user
  agreed to one infrastructure library, YFex.Cluster, for the vendor cloud, on-premises central and (in the last phases,
  through Offline/Installations) shop sites. The user wants every point discussed recorded here, starting small, with the site
  scenarios in the final phases. Prefix ⚑CL checked unused (⚑C, ⚑L, ⚑LC are taken or close). Names of existing YFex code
  checked against source ([01](01-current-state-and-inventory.md)). Audience: the user first, then the sessions that implement
  the phases (10 §4) and the owners of the libraries that adopt it (10 §2).
