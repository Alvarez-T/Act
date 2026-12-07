# 11 — Why, model and example

The old README's opening sections. No NuGet package is added: everything uses the BCL (`HMACSHA256`, `ECDsa`, `FrozenDictionary`)
and projects that already exist. Names in code blocks are normative unless marked `// (sketch)`; where a decision changed a detail
of a later file, the decision row in [decisions.md](decisions.md) wins.

## 1. Why

YFex already has a good authorization library. Most libraries consume its contracts. The problems are the **seams around it**
(full inventory with paths: [01](01-current-state-and-inventory.md)):

- **D1 (security):** `[RequirePermission]` on a message and `b.ForMessage<T>()` fill a table that **no CQRS dispatcher reads**. Only
  HTTP enforces it.
- **D2/D3:** Cqrs has its own authorizer vocabulary over `ClaimsPrincipal`. `.RequireAuthorization("x")` and `.Authorize<T>()`
  **always deny**. Messaging.Rpc needs a `[ThreadStatic]` hand-off to avoid rebuilding the caller's context.
- **D7/D8:** permission versions, change signals and the permission snapshot live inside the RPC transport. Desktop/HTTP hosts and
  client UIs cannot use them.
- **D9/D10:** Rules has a private approval-token system and Cqrs a second "does user X hold P" directory. Privacy reveal,
  impersonation and plain commands need the same mechanism.
- **D11:** impersonation reads a raw case-sensitive claim, ignores roles, works only over HTTP and loses the real actor.
- **D12:** search/AI show actions using one permission per capability, then dispatch denies them.
- **D5:** Cqrs and Rules permissions are never checked against catalogs, so a typo is an approval nobody can give.

## 2. The mental model

```
   DECLARE (once, where it belongs)            COMPILE (startup, one table)                 ASK (runtime, one evaluator)
 ┌───────────────────────────────────┐    ┌───────────────────────────────────────┐    ┌────────────────────────────────────────┐
 │ catalogs   [PermissionCatalog]    │    │ catalog check (Cqrs, Rules, routes…)  │    │ IMessageAuthorization  (dispatchers)   │
 │ messages   aggregate configuration│───►│ PolicyKey → CompiledPolicy            │───►│ IPolicyEvaluator.IsVisible (UI/search) │
 │            (attribute also works) │    │   permission mask + roles + resource  │    │ verdict: Allowed | Unauthenticated |   │
 │ screens    [RequirePermission] VM │    │   + policy + approval + justification │    │  Forbidden(missing) | ApprovalRequired │
 │ commands   [RequirePermission]    │    │ caller context per (subject, scope,   │    │  | JustificationRequired               │
 │            on [StateCommand]      │    │   version) — bitset, cached           │    │ events → core probes (logging/audit)   │
 │ data       [Sensitive] (Privacy)  │    │                                       │    │                                        │
 └───────────────────────────────────┘    └───────────────────────────────────────┘    └────────────────────────────────────────┘
```

## 3. One example, end to end

```csharp
// ✍ Dev writes — the catalog declares Permission properties; the generator implements them (⚑Z2)
[PermissionCatalog]
public static partial class SalesPermissions
{
    [Permission("sales.void", Name = "Cancelar venda")]                 public static partial Permission SaleVoid { get; }
    [Permission("sales.void.approve", Name = "Aprovar cancelamento")]   public static partial Permission SaleVoidApprove { get; }
}

b.Command<VoidSale, Receipt>()                                                     // aggregate configuration
    .RequirePermission(SalesPermissions.SaleVoid)
    .RequireApproval(SalesPermissions.SaleVoidApprove, bind: command => command.SaleId);

public partial class SaleViewModel : PageViewModel
{
    [StateCommand, RequirePermission(SalesPermissions.Ids.SaleVoid)] private Task VoidAsync(CancellationToken ct) => …;   // attributes use Ids
}
```

**Result, with no other code:** the Void button is disabled for cashiers without `sales.void`. Search and the AI agent offer "Cancelar
venda" only to holders. The server (LocalDispatcher, RPC, Wolverine, HTTP) denies non-holders with `Error` case
`Forbidden(missing: sales.void)`. A holder gets `ApprovalRequired`, which opens the same supervisor dialog the rules engine already
uses. The approval is a signed token bound to that sale. Offline tokens are capped and flagged. Issuance, use and server-side denials
are emitted as authorization events through the core probes, with the real actor, even during impersonation.

## 4. Open questions (not blocking Z-P0–Z-P6)

- **Farms:** which shared store backs `IPermissionVersions` (Postgres row, Redis, bus-fed in-memory)? Today in-memory only.
- **Roles catalog:** should app roles get a `[RoleCatalog]` (display names + default role → permission map for an admin screen),
  like permissions? Today roles are free strings from the identity provider.
- **Identity provider claims shape** for `scoped_role`/`scoped_permission` and the RFC 8693 `act` claim (user impersonation).
- **Offline/LAN topology** — owned by the `offline` (YFex.Offline) design (see §5).

## 5. Scope boundaries

- **Supersedes:** `../authorization-design.md` and `../authorization-capabilities-overview.md` (most of them was implemented;
  01 §1 lists what exists).
- **Out of scope, separate design:** offline operation on a standalone device vs a shop LAN with a local "store server", including
  how cached authorization data is protected against tampering — [offline](../offline/README.md). This design only defines the
  snapshot format and its integrity hook (05 §2).
