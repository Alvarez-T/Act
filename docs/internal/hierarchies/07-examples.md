# 07 — Before and after

All code `// (sketch)`: names follow 05 and 02 and are checked against source when each phase starts. "Before" is what an
app writes today with the current libraries.

## 1. A category tree query: products below "Beverages", two levels deep

**Before**: a recursive CTE written by hand, once per engine, no depth guard, no cycle guard:

```csharp
// PostgreSQL and SQLite; SQL Server needs no RECURSIVE and OPTION (MAXRECURSION); Oracle needs the column list
const string Sql = """
    WITH RECURSIVE sub(id, depth) AS (
        SELECT id, 0 FROM category WHERE id = @root
        UNION ALL
        SELECT c.id, s.depth + 1 FROM category c JOIN sub s ON c.parent_id = s.id WHERE s.depth < 2)
    SELECT p.* FROM product p WHERE p.category_id IN (SELECT id FROM sub)
    """;
var rows = await db.QueryAsync(Sql, P().Add("root", beverages.Value), ProductRow.Read, ct);
```

**After**: the category row is marked once; the query names the relation, the dialect writes a range seek:

```csharp
[DataTable("category"), Hierarchy]
public sealed partial record CategoryRow([property: Key] CategoryId Id,
    [property: HierarchyParent] CategoryId? ParentId,
    [property: HierarchyPath] HierarchyPath<CategoryId> Path,
    [property: HierarchyDepth] short Depth,
    [property: HierarchyChildCount] int ChildCount,
    string Name);

var q = SqlQueryBuilder.Select("p.*").From("product p")
    .Where(CategoryRow.Tree.Below(ProductRow.Columns.CategoryId, beverages, maxDepth: 2));
//  → p.category_id IN (SELECT c.id FROM category c WHERE c.id = @n OR (c.path >= @lo AND c.path < @hi AND c.depth <= @d))
```

Cons: the table gains three maintained columns and every structural write goes through `CategoryRow.Tree`
(`AddAsync`, `MoveAsync`); a raw `UPDATE category SET parent_id = …` elsewhere leaves paths wrong until `Verify(repair)`.

## 2. A tree grid with lazy loading: the chart of accounts with balances

**Before**: the view model loads every account, builds the tree by `ParentId`, and computes balances for all of them:

```csharp
public ObservableCollection<AccountNode> Roots { get; } = [];

async Task LoadAsync(CancellationToken ct)
{
    var all = await queries.Send(new Accounts.All(), ct);                 // 40 000 rows, every time the screen opens
    var byParent = all.ToLookup(a => a.ParentId);
    foreach (var root in byParent[null]) Roots.Add(Build(root));          // recursion, one object per account
    AccountNode Build(AccountRow r) => new(r) { Children = [.. byParent[r.Id].Select(Build)] };
}
```

```xml
<y:YTreeView ItemsSource="{Binding Roots}">
  <y:YTreeView.ItemTemplate><TreeDataTemplate ItemsSource="{Binding Children}">…</TreeDataTemplate></y:YTreeView.ItemTemplate>
</y:YTreeView>
```

**After**: one line in the view model, the grid asks for each level when it opens:

```csharp
public ObservableTree<AccountId, AccountRow> Accounts => field ??= new(
    (request, ct) => queries.Send(new Accounts.Children(request), ct),   // Cqrs query answering TreePage (⚑HR27)
    pageSize: 200);

// handler: the generated source does the SQL (02 §3); balances only for the rows of this page
public ValueTask<TreePage<AccountId, AccountRow>> Handle(Accounts.Children q, CancellationToken ct)
    => AccountRow.Tree.Source(db).ChildrenAsync(q.Request, ct);
```

```xml
<y:YTreeDataGrid ItemsSource="{Binding Accounts}" RenderMode="Light">
  <y:YDataGridColumn Header="Account" Binding="{Binding Name}" />       <!-- first column: chevron + indent by Depth -->
  <y:YDataGridColumn Header="Balance" Binding="{Binding Balance}" Format="Money" />
</y:YTreeDataGrid>
```

What the user sees: the 8 roots with "(12)" counts at once; expanding "1.01" loads its 200 first children; "⋯ 312 more"
loads the next page; "go to 1.01.02.007" opens the chain in 5 queries. Cons: sorting applies within a level only;
a column total over the whole tree needs a server rollup (⚑HR18), not a sum of loaded rows.

The same four pieces as a flat list with `PagedList` (core `ObservablePagedCollection`'s example), so a tree query goes
through Cqrs like every other paged query (⚑HR27):

| Flat list (exists) | Tree | Difference |
|---|---|---|
| `PageRequest(Page, PageSize, View)` | `TreeRequest(Parent, View, Limit, After)` | which parent; a keyset cursor instead of a page number (⚑HR23) |
| `IQuery<PagedList<T>>`, handler returns `PagedList.From(…)` | `IQuery<TreePage<TKey, TRow>>`, handler calls the generated source, or filters by `parent_id` by hand for a table not marked `[Hierarchy]` | rows carry `TreeNodeInfo` (depth, child count) for indent and chevron |
| `ObservablePagedCollection<T>` | `ObservableTree<TKey, TRow>` | one page per expanded node |
| `YDataGrid` | `YTreeDataGrid` | indent and chevron in the first column |

## 3. A filter `Below(node)`

**Before** (filters ⚑FL37 as proposed, `CategoryId` is a plain key): the app's `IHierarchySource<CategoryId>` expands
beverages into every descendant key, sent as an `IN` list:

```csharp
new ProductSearch(Category: HierarchyFilter.Below(beverages));
// resolve: source.ExpandAsync → ValueSet<CategoryId> of 4 812 keys → array parameter
// in memory: the same set; a new subcategory is missed until the source's cache expires
```

**After**: the bridge knows `CategoryId` is the key of `CategoryRow`'s hierarchy (generated registration, 05 §4):

```csharp
new ProductSearch(Category: HierarchyFilter.Below(beverages));          // unchanged call site
// SQL: p.category_id IN (SELECT id FROM category WHERE id = @n OR (path >= @lo AND path < @hi)) — no expansion
// in memory: HierarchyIndex<CategoryId>.Below(beverages), cached, invalidated by TreeChange
// TenancyPath / AccountCode filters: IsWithin in memory, the range on the column in SQL
```

Cons: needs `YFex.Data.Hierarchies` beside `YFex.Data.Filtering`; trees outside the database still expand.

## 4. An event-sourced org chart

**Before**: each unit is its own aggregate with a `ParentId`; nothing stops two concurrent moves from creating a cycle,
and the read model answers "everyone under Sales" by walking children one query per level:

```csharp
[EventSourced]
public sealed partial class OrgUnit : Aggregate<OrgUnitId, OrgUnitEvent>
{
    public OrgUnitId? ParentId { get; private set; }
    public void MoveTo(OrgUnitId parent) => Raise(new UnitMoved(Id, parent));   // cycle check impossible here
}
```

**After**: the structure is one aggregate per chart with a `HierarchyIndex` as state; units keep their details in their
own streams; the projection uses the shared writer:

```csharp
public sealed record UnitAdded(OrgUnitId Node, OrgUnitId? Parent) : IHierarchyEvent<OrgUnitId> { … Kind => Added }
public sealed record UnitMoved(OrgUnitId Node, OrgUnitId Parent) : IHierarchyEvent<OrgUnitId> { … Kind => Moved }

[EventSourced]
public sealed partial class OrgChart : Aggregate<OrgChartId, OrgChartEvent>
{
    private readonly HierarchyIndex<OrgUnitId> _units = new();

    public Result<OrgError> Move(OrgUnitId unit, OrgUnitId newParent) => _units.CanMove(unit, newParent) switch
    {
        MoveCheck.Ok => Raise(new UnitMoved(unit, newParent)),
        MoveCheck.Cycle => OrgError.WouldCreateCycle,
        _ => OrgError.UnknownUnit,
    };

    void Apply(UnitAdded e) => _units.Add(e.Node, e.Parent);
    void Apply(UnitMoved e) => _units.Move(e.Node, e.Parent);
}

[Projection]
public sealed partial class OrgChartReadModel(IHierarchyWriter<OrgUnitId> tree)
{
    public ValueTask On(IHierarchyEvent<OrgUnitId> e, CancellationToken ct) => tree.ApplyAsync(e, ct);
}

// read side: "everyone under Sales" is one range; "the chart on 2026-03-01" is a fold up to that date (03 §4)
var staff = await db.QueryAsync(EmployeeRow.Select.Where(OrgUnitRow.Tree.Below(EmployeeRow.Columns.UnitId, sales)), ct);
```

Cons: every structural change of the chart goes through one stream (fine for org charts, measured for busy trees,
⚑HR20); unit details and structure are two event streams the UI must show together.

## 5. Settings inherited down the tenancy tree (D2)

```csharp
// before (each owner): split the scope text, rebuild prefixes, look each one up
// after: the key walks itself, no allocation
foreach (var scope in store.Path.SelfAndAncestors())          // 0=acme/1=sul/2=loja7 → 0=acme/1=sul → 0=acme → root
    if (settings.TryGet(scope, out var zone)) return zone;
```
