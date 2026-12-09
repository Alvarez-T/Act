using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using YFex.Filters;

namespace YFex.Hierarchies;

/// <summary>Whether <see cref="HierarchyIndex{TKey}.Move"/> may run (hierarchies 05 §3).</summary>
public enum MoveCheck : byte
{
    /// <summary>The move keeps the tree valid.</summary>
    Ok,

    /// <summary>The new parent is the node itself or lies below it.</summary>
    Cycle,

    /// <summary>The node or the new parent is not in the index.</summary>
    MissingNode,

    /// <summary>The subtree's deepest node would pass <see cref="HierarchyIndex{TKey}.MaxLevels"/>.</summary>
    TooDeep,
}

/// <summary>What <see cref="HierarchyIndex{TKey}.Remove"/> does with the node's children.</summary>
public enum RemoveMode : byte
{
    /// <summary>Remove only a node without children; a node with children is refused.</summary>
    RefuseIfChildren,

    /// <summary>Remove the node and everything below it.</summary>
    Subtree,

    /// <summary>Remove the node; its children take its place under its parent, in their order.</summary>
    LiftChildren,
}

/// <summary>
/// A tree of keys in memory (hierarchies ⚑HR4, 05 §3): parent links and sibling order kept in flat arrays of slots (no node
/// objects), so a million nodes build in well under a second and every walk is a loop over arrays. The fold state of an
/// event-sourced structure, the cache of a small tree (⚑HR26), the expansion behind <c>HierarchyFilter</c> and the model of
/// menus and settings trees.
/// <para>
/// Depth counts from the top: a node without parent has depth 0, as the <c>depth</c> column of a <c>[Hierarchy]</c> table
/// (02 §1); its <see cref="HierarchyPath{TKey}"/> has one level more. A node is at most <see cref="MaxLevels"/> levels deep.
/// A <see langword="null"/> parent means "no parent": <c>Add(node, null)</c> adds a top-level node, <c>ChildrenOf(null)</c>
/// lists them (⚑HR42).
/// </para>
/// <para>
/// Not safe for concurrent writes. Give readers on other threads a <see cref="Snapshot"/>. Enumerators throw when the index
/// changes under them. Methods that read a node throw <see cref="KeyNotFoundException"/> when it is not in the index; <see cref="Add"/>,
/// <see cref="Remove"/>, <see cref="CanMove"/> and <see cref="Contains"/> report it instead, and <see cref="Below"/> keeps it as itself.
/// </para>
/// <para>JSON: <c>{"keys":[12,57,203],"parents":[-1,0,1]}</c>, nodes in depth-first order, each parent as the position of its
/// key in <c>keys</c> (−1: no parent). The keys are written by <typeparamref name="TKey"/>'s own converter.</para>
/// </summary>
/// <example><code>
/// var tree = new HierarchyIndex&lt;long&gt;();
/// tree.Add(1, null);                     // a top-level node
/// tree.Add(2, 1);
/// tree.Add(3, 1, position: 0);           // before 2
/// if (tree.CanMove(1, 3) is MoveCheck.Cycle) …
/// foreach (long child in tree.ChildrenOf(1)) …                   // 3, 2
/// foreach (long key in tree.SelfAndAncestors(2)) …               // 2, 1
/// ValueSet&lt;long&gt; ids = tree.Below(1);                             // 1, 3, 2
/// </code></example>
[JsonConverter(typeof(HierarchyIndexJsonConverter<>))]
public sealed class HierarchyIndex<TKey> : IHierarchySource<TKey> where TKey : struct, IEquatable<TKey>
{
    /// <summary>Default for <see cref="MaxLevels"/>: as deep as a <see cref="HierarchyPath{TKey}"/> may be.</summary>
    public const int DefaultMaxLevels = 32;

    // Slot 0 is the virtual parent of the top-level nodes, so they are siblings like any others.
    private const int Top = 0;
    private const int NoSlot = -1;
    private const int FreeSlot = -2;

    private readonly Dictionary<TKey, int> _slots;
    private TKey[] _keys;
    private int[] _parent;
    private int[] _firstChild;
    private int[] _lastChild;
    private int[] _next;
    private int[] _previous;
    private int[] _childCount;
    private int _used;
    private int _freeHead = NoSlot;
    private long _version;

    /// <summary>An empty index.</summary>
    /// <param name="capacity">Nodes to make room for up front.</param>
    /// <param name="maxLevels">How many levels deep a node may be (a top-level node is one level).</param>
    public HierarchyIndex(int capacity = 0, int maxLevels = DefaultMaxLevels)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(capacity);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLevels, 1);
        MaxLevels = maxLevels;
        _slots = new Dictionary<TKey, int>(capacity);
        int size = Math.Max(capacity + 1, 4);
        _keys = new TKey[size];
        _parent = new int[size];
        _firstChild = new int[size];
        _lastChild = new int[size];
        _next = new int[size];
        _previous = new int[size];
        _childCount = new int[size];
        _parent[Top] = NoSlot;
        _firstChild[Top] = _lastChild[Top] = _next[Top] = _previous[Top] = NoSlot;
        _used = 1;
    }

    private HierarchyIndex(HierarchyIndex<TKey> source)
    {
        MaxLevels = source.MaxLevels;
        _slots = new Dictionary<TKey, int>(source._slots);
        _keys = source._keys[..source._used];
        _parent = source._parent[..source._used];
        _firstChild = source._firstChild[..source._used];
        _lastChild = source._lastChild[..source._used];
        _next = source._next[..source._used];
        _previous = source._previous[..source._used];
        _childCount = source._childCount[..source._used];
        _used = source._used;
        _freeHead = source._freeHead;
        _version = source._version;
        IsReadOnly = true;
    }

    /// <summary>The number of nodes.</summary>
    public int Count => _slots.Count;

    /// <summary>How many levels deep a node may be; a top-level node is one level.</summary>
    public int MaxLevels { get; }

    /// <summary>Changes on every add, move and remove: a cache keyed by it knows when the tree changed.</summary>
    public long Version => _version;

    /// <summary>True for a <see cref="Snapshot"/>: every change throws.</summary>
    public bool IsReadOnly { get; }

    /// <summary>True when <paramref name="node"/> is in the index.</summary>
    public bool Contains(TKey node) => _slots.ContainsKey(node);

    /// <summary>The parent of <paramref name="node"/>; null for a top-level node.</summary>
    public TKey? ParentOf(TKey node)
    {
        int parent = _parent[SlotOf(node)];
        return parent == Top ? null : _keys[parent];
    }

    /// <summary>The depth of <paramref name="node"/>: 0 for a top-level node.</summary>
    public int Depth(TKey node) => DepthOf(SlotOf(node));

    /// <summary>The number of children of <paramref name="parent"/>; of top-level nodes when null.</summary>
    public int ChildCount(TKey? parent) => _childCount[SlotOrTop(parent)];

    /// <summary>The children of <paramref name="parent"/> in sibling order; the top-level nodes when null.</summary>
    public ChildEnumerator ChildrenOf(TKey? parent) => new(this, SlotOrTop(parent));

    /// <summary><paramref name="node"/>, then its parent and each ancestor up to its top-level node.</summary>
    public AncestorEnumerator SelfAndAncestors(TKey node) => new(this, SlotOf(node));

    /// <summary>
    /// The strict descendants of <paramref name="node"/> (every node when null) in depth-first order, each parent before its
    /// children and siblings in their order, at most <paramref name="maxDepth"/> levels below it (1: the children only).
    /// </summary>
    public DescendantEnumerator Descendants(TKey? node, int maxDepth = int.MaxValue)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxDepth, 1);
        return new DescendantEnumerator(this, SlotOrTop(node), maxDepth);
    }

    /// <summary>
    /// <paramref name="nodes"/> and everything below them, each key once: the expansion of <c>HierarchyFilter.Below</c>
    /// (filters 04 §4). A node that is not in the index stays as itself, so rows that name it still match.
    /// </summary>
    public ValueSet<TKey> Below(params ReadOnlySpan<TKey> nodes)
    {
        var given = new HashSet<int>(nodes.Length);
        HashSet<TKey>? unknown = null;
        foreach (TKey node in nodes)
        {
            if (_slots.TryGetValue(node, out int slot)) given.Add(slot);
            else (unknown ??= []).Add(node);
        }

        var result = new List<TKey>(given.Count + (unknown?.Count ?? 0));
        foreach (int slot in given)
        {
            if (HasGivenAncestor(slot, given)) continue;
            result.Add(_keys[slot]);
            var walk = new DescendantEnumerator(this, slot, int.MaxValue);
            while (walk.MoveNext()) result.Add(walk.Current);
        }
        if (unknown is not null) result.AddRange(unknown);
        return ValueSet.In<TKey>(CollectionsMarshal.AsSpan(result));
    }

    /// <summary>Adds <paramref name="node"/> under <paramref name="parent"/> (top level when null).</summary>
    /// <param name="node">The new node.</param>
    /// <param name="parent">Its parent, already in the index; null for a top-level node.</param>
    /// <param name="position">Its place among the siblings: 0 first, −1 last.</param>
    /// <returns>False when <paramref name="node"/> is already in the index (nothing changes).</returns>
    /// <exception cref="ArgumentException">The parent is not in the index, or the node would pass <see cref="MaxLevels"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="position"/> is below −1 or past the last sibling.</exception>
    public bool Add(TKey node, TKey? parent, int position = -1)
    {
        ThrowIfReadOnly();
        if (_slots.ContainsKey(node)) return false;
        int parentSlot = Top;
        if (parent is { } p && !_slots.TryGetValue(p, out parentSlot))
            throw new ArgumentException("The parent is not in the index.", nameof(parent));
        if (LevelsOf(parentSlot) + 1 > MaxLevels)
            throw new ArgumentException($"The node would be deeper than {MaxLevels} levels.", nameof(parent));
        CheckPosition(parentSlot, position);

        int slot = NewSlot();
        _keys[slot] = node;
        _firstChild[slot] = _lastChild[slot] = NoSlot;
        _childCount[slot] = 0;
        Link(slot, parentSlot, position);
        _slots.Add(node, slot);
        _version++;
        return true;
    }

    /// <summary>Whether <paramref name="node"/> may move under <paramref name="newParent"/> (top level when null).</summary>
    public MoveCheck CanMove(TKey node, TKey? newParent)
    {
        if (!_slots.TryGetValue(node, out int slot)) return MoveCheck.MissingNode;
        int parentSlot = Top;
        if (newParent is { } p && !_slots.TryGetValue(p, out parentSlot)) return MoveCheck.MissingNode;
        for (int s = parentSlot; s != Top; s = _parent[s])
            if (s == slot) return MoveCheck.Cycle;
        return LevelsOf(parentSlot) + HeightOf(slot) > MaxLevels ? MoveCheck.TooDeep : MoveCheck.Ok;
    }

    /// <summary>Moves <paramref name="node"/> and its subtree under <paramref name="newParent"/> (top level when null), or to another place among the same siblings.</summary>
    /// <param name="position">Its place among the new siblings once it is there: 0 first, −1 last.</param>
    /// <exception cref="InvalidOperationException"><see cref="CanMove"/> is not <see cref="MoveCheck.Ok"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="position"/> is below −1 or past the last sibling.</exception>
    public void Move(TKey node, TKey? newParent, int position = -1)
    {
        ThrowIfReadOnly();
        MoveCheck check = CanMove(node, newParent);
        if (check != MoveCheck.Ok) throw new InvalidOperationException($"The move is refused: {check}.");
        int slot = _slots[node];
        int parentSlot = newParent is { } p ? _slots[p] : Top;
        int siblings = _childCount[parentSlot] - (_parent[slot] == parentSlot ? 1 : 0);
        if (position < -1 || position > siblings) throw new ArgumentOutOfRangeException(nameof(position));
        Unlink(slot);
        Link(slot, parentSlot, position);
        _version++;
    }

    /// <summary>Removes <paramref name="node"/>; <paramref name="mode"/> says what happens to its children.</summary>
    /// <returns>False when <paramref name="node"/> is not in the index.</returns>
    /// <exception cref="InvalidOperationException"><see cref="RemoveMode.RefuseIfChildren"/> and the node has children.</exception>
    public bool Remove(TKey node, RemoveMode mode)
    {
        ThrowIfReadOnly();
        if (!_slots.TryGetValue(node, out int slot)) return false;
        switch (mode)
        {
            case RemoveMode.RefuseIfChildren:
                if (_childCount[slot] > 0) throw new InvalidOperationException("The node has children.");
                Unlink(slot);
                Free(slot);
                break;
            case RemoveMode.Subtree:
                Unlink(slot);
                FreeSubtree(slot);
                break;
            case RemoveMode.LiftChildren:
                LiftChildren(slot);
                Unlink(slot);
                Free(slot);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(mode));
        }
        _version++;
        return true;
    }

    /// <summary>A read-only copy for readers on other threads; this index itself when it is already one.</summary>
    public HierarchyIndex<TKey> Snapshot() => IsReadOnly ? this : new HierarchyIndex<TKey>(this);

    ValueTask<ValueSet<TKey>> IHierarchySource<TKey>.BelowAsync(IReadOnlyList<TKey> nodes, CancellationToken cancellationToken)
    {
        var keys = new TKey[nodes.Count];
        for (int i = 0; i < keys.Length; i++) keys[i] = nodes[i];
        return ValueTask.FromResult(Below(keys));
    }

    ValueTask<IReadOnlyList<TKey>> IHierarchySource<TKey>.PathOfAsync(TKey node, CancellationToken cancellationToken)
    {
        if (!_slots.TryGetValue(node, out int slot)) return ValueTask.FromResult<IReadOnlyList<TKey>>([]);
        var path = new TKey[DepthOf(slot) + 1];
        for (int i = path.Length - 1; slot != Top; slot = _parent[slot], i--) path[i] = _keys[slot];
        return ValueTask.FromResult<IReadOnlyList<TKey>>(path);
    }

    ValueTask<IReadOnlyList<TKey>> IHierarchySource<TKey>.ChildrenKeysAsync(TKey? parent, CancellationToken cancellationToken)
    {
        int parentSlot = Top;
        if (parent is { } p && !_slots.TryGetValue(p, out parentSlot)) return ValueTask.FromResult<IReadOnlyList<TKey>>([]);
        var children = new TKey[_childCount[parentSlot]];
        int i = 0;
        for (int s = _firstChild[parentSlot]; s != NoSlot; s = _next[s]) children[i++] = _keys[s];
        return ValueTask.FromResult<IReadOnlyList<TKey>>(children);
    }

    private int SlotOf(TKey node)
        => _slots.TryGetValue(node, out int slot) ? slot : throw new KeyNotFoundException($"The node '{node}' is not in the index.");

    private int SlotOrTop(TKey? node) => node is { } key ? SlotOf(key) : Top;

    private int DepthOf(int slot)
    {
        int depth = -1;
        for (; slot != Top; slot = _parent[slot]) depth++;
        return depth;
    }

    // Levels from the top down to the slot: 0 for the virtual top, 1 for a top-level node.
    private int LevelsOf(int slot) => DepthOf(slot) + 1;

    // Levels of the subtree under the slot, the slot included: 1 for a leaf.
    private int HeightOf(int slot)
    {
        int height = 1;
        var walk = new DescendantEnumerator(this, slot, int.MaxValue);
        while (walk.MoveNext()) height = Math.Max(height, walk.RelativeDepth + 1);
        return height;
    }

    private bool HasGivenAncestor(int slot, HashSet<int> given)
    {
        for (int s = _parent[slot]; s != Top; s = _parent[s])
            if (given.Contains(s)) return true;
        return false;
    }

    private void CheckPosition(int parentSlot, int position)
    {
        if (position < -1 || position > _childCount[parentSlot]) throw new ArgumentOutOfRangeException(nameof(position));
    }

    private int NewSlot()
    {
        if (_freeHead != NoSlot)
        {
            int free = _freeHead;
            _freeHead = _next[free];
            return free;
        }
        if (_used == _keys.Length) Grow();
        return _used++;
    }

    private void Grow()
    {
        int size = _keys.Length * 2;
        Array.Resize(ref _keys, size);
        Array.Resize(ref _parent, size);
        Array.Resize(ref _firstChild, size);
        Array.Resize(ref _lastChild, size);
        Array.Resize(ref _next, size);
        Array.Resize(ref _previous, size);
        Array.Resize(ref _childCount, size);
    }

    private void Link(int slot, int parentSlot, int position)
    {
        _parent[slot] = parentSlot;
        int before = NoSlot;
        if (position >= 0 && position < _childCount[parentSlot])
        {
            before = _firstChild[parentSlot];
            for (int i = 0; i < position; i++) before = _next[before];
        }
        if (before == NoSlot)
        {
            int last = _lastChild[parentSlot];
            _previous[slot] = last;
            _next[slot] = NoSlot;
            if (last == NoSlot) _firstChild[parentSlot] = slot;
            else _next[last] = slot;
            _lastChild[parentSlot] = slot;
        }
        else
        {
            int previous = _previous[before];
            _previous[slot] = previous;
            _next[slot] = before;
            _previous[before] = slot;
            if (previous == NoSlot) _firstChild[parentSlot] = slot;
            else _next[previous] = slot;
        }
        _childCount[parentSlot]++;
    }

    private void Unlink(int slot)
    {
        int parentSlot = _parent[slot];
        int previous = _previous[slot], next = _next[slot];
        if (previous == NoSlot) _firstChild[parentSlot] = next;
        else _next[previous] = next;
        if (next == NoSlot) _lastChild[parentSlot] = previous;
        else _previous[next] = previous;
        _childCount[parentSlot]--;
        _previous[slot] = _next[slot] = NoSlot;
    }

    // Puts the slot's children in its place among its siblings, in their order; the slot stays linked after them.
    private void LiftChildren(int slot)
    {
        int first = _firstChild[slot];
        if (first == NoSlot) return;
        int last = _lastChild[slot], parentSlot = _parent[slot];
        for (int s = first; s != NoSlot; s = _next[s]) _parent[s] = parentSlot;
        int previous = _previous[slot];
        _previous[first] = previous;
        if (previous == NoSlot) _firstChild[parentSlot] = first;
        else _next[previous] = first;
        _next[last] = slot;
        _previous[slot] = last;
        _childCount[parentSlot] += _childCount[slot];
        _firstChild[slot] = _lastChild[slot] = NoSlot;
        _childCount[slot] = 0;
    }

    private void FreeSubtree(int root)
    {
        var slots = new List<int> { root };
        var walk = new DescendantEnumerator(this, root, int.MaxValue);
        while (walk.MoveNext()) slots.Add(walk.CurrentSlot);
        foreach (int slot in slots) Free(slot);
    }

    private void Free(int slot)
    {
        _slots.Remove(_keys[slot]);
        _keys[slot] = default;
        _parent[slot] = FreeSlot;
        _firstChild[slot] = _lastChild[slot] = _previous[slot] = NoSlot;
        _childCount[slot] = 0;
        _next[slot] = _freeHead;
        _freeHead = slot;
    }

    private void ThrowIfReadOnly()
    {
        if (IsReadOnly) throw new InvalidOperationException("A snapshot cannot change.");
    }

    private void ThrowIfChanged(long version)
    {
        if (version != _version) throw new InvalidOperationException("The index changed during the enumeration.");
    }

    /// <summary>The children of one parent in sibling order.</summary>
    public struct ChildEnumerator
    {
        private readonly HierarchyIndex<TKey> _index;
        private readonly long _version;
        private int _slot;
        private int _nextSlot;

        internal ChildEnumerator(HierarchyIndex<TKey> index, int parentSlot)
        {
            _index = index;
            _version = index._version;
            _slot = NoSlot;
            _nextSlot = index._firstChild[parentSlot];
            Count = index._childCount[parentSlot];
        }

        /// <summary>The number of children.</summary>
        public int Count { get; }

        /// <summary>The child at the current step.</summary>
        public readonly TKey Current => _index._keys[_slot];

        /// <summary>Moves to the next sibling; false after the last.</summary>
        public bool MoveNext()
        {
            _index.ThrowIfChanged(_version);
            if (_nextSlot == NoSlot) return false;
            _slot = _nextSlot;
            _nextSlot = _index._next[_slot];
            return true;
        }

        /// <summary>Lets <c>foreach</c> use the enumerator directly.</summary>
        public readonly ChildEnumerator GetEnumerator() => this;
    }

    /// <summary>A node, then its parent and each ancestor up to its top-level node.</summary>
    public struct AncestorEnumerator
    {
        private readonly HierarchyIndex<TKey> _index;
        private readonly long _version;
        private int _slot;
        private int _nextSlot;

        internal AncestorEnumerator(HierarchyIndex<TKey> index, int slot)
        {
            _index = index;
            _version = index._version;
            _slot = NoSlot;
            _nextSlot = slot;
        }

        /// <summary>The key at the current step.</summary>
        public readonly TKey Current => _index._keys[_slot];

        /// <summary>Moves one level up; false after the top-level node.</summary>
        public bool MoveNext()
        {
            _index.ThrowIfChanged(_version);
            if (_nextSlot == Top) return false;
            _slot = _nextSlot;
            _nextSlot = _index._parent[_slot];
            return true;
        }

        /// <summary>Lets <c>foreach</c> use the enumerator directly.</summary>
        public readonly AncestorEnumerator GetEnumerator() => this;
    }

    /// <summary>The strict descendants of a node in depth-first order, without a stack: the walk follows the parent and sibling links.</summary>
    public struct DescendantEnumerator
    {
        private readonly HierarchyIndex<TKey> _index;
        private readonly long _version;
        private readonly int _root;
        private readonly int _maxDepth;
        private int _slot;
        private int _depth;
        private bool _started;

        internal DescendantEnumerator(HierarchyIndex<TKey> index, int root, int maxDepth)
        {
            _index = index;
            _version = index._version;
            _root = root;
            _maxDepth = maxDepth;
            _slot = root;
            _depth = 0;
            _started = false;
        }

        /// <summary>The key at the current step.</summary>
        public readonly TKey Current => _index._keys[_slot];

        /// <summary>Levels below the node the walk started from: 1 for its children.</summary>
        public readonly int RelativeDepth => _depth;

        internal readonly int CurrentSlot => _slot;

        /// <summary>Moves to the next node in depth-first order; false after the last.</summary>
        public bool MoveNext()
        {
            HierarchyIndex<TKey> index = _index;
            index.ThrowIfChanged(_version);
            if (_started && _slot == _root) return false;
            _started = true;

            if (_depth < _maxDepth)
            {
                int child = index._firstChild[_slot];
                if (child != NoSlot)
                {
                    _slot = child;
                    _depth++;
                    return true;
                }
            }
            while (_slot != _root)
            {
                int next = index._next[_slot];
                if (next != NoSlot)
                {
                    _slot = next;
                    return true;
                }
                _slot = index._parent[_slot];
                _depth--;
            }
            return false;
        }

        /// <summary>Lets <c>foreach</c> use the enumerator directly.</summary>
        public readonly DescendantEnumerator GetEnumerator() => this;
    }
}

/// <summary>
/// JSON of <see cref="HierarchyIndex{TKey}"/>: <c>{"keys":[…],"parents":[…]}</c> in depth-first order, each parent the position
/// of its key in <c>keys</c>, −1 for a top-level node. A source-generated context must list <typeparamref name="TKey"/>.
/// </summary>
public sealed class HierarchyIndexJsonConverter<TKey> : JsonConverter<HierarchyIndex<TKey>> where TKey : struct, IEquatable<TKey>
{
    private static readonly JsonEncodedText KeysName = JsonEncodedText.Encode("keys");
    private static readonly JsonEncodedText ParentsName = JsonEncodedText.Encode("parents");

    /// <inheritdoc />
    public override HierarchyIndex<TKey>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null) return null;
        if (reader.TokenType != JsonTokenType.StartObject) throw new JsonException("A hierarchy index is an object.");
        var info = (JsonTypeInfo<TKey>)options.GetTypeInfo(typeof(TKey));
        List<TKey>? keys = null;
        List<int>? parents = null;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.TokenType != JsonTokenType.PropertyName) throw new JsonException("Expected \"keys\" or \"parents\".");
            bool isKeys = reader.ValueTextEquals(KeysName.EncodedUtf8Bytes);
            if (!isKeys && !reader.ValueTextEquals(ParentsName.EncodedUtf8Bytes)) throw new JsonException("Expected \"keys\" or \"parents\".");
            reader.Read();
            if (reader.TokenType != JsonTokenType.StartArray) throw new JsonException("\"keys\" and \"parents\" are arrays.");
            if (isKeys)
            {
                keys = [];
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray) keys.Add(JsonSerializer.Deserialize(ref reader, info));
            }
            else
            {
                parents = [];
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray) parents.Add(reader.GetInt32());
            }
        }
        keys ??= [];
        parents ??= [];
        if (keys.Count != parents.Count) throw new JsonException("\"keys\" and \"parents\" have different lengths.");

        var index = new HierarchyIndex<TKey>(keys.Count);
        for (int i = 0; i < keys.Count; i++)
        {
            int parent = parents[i];
            if (parent < -1 || parent >= i) throw new JsonException("A parent comes before its children in \"parents\".");
            bool added;
            try
            {
                added = index.Add(keys[i], parent < 0 ? null : keys[parent]);
            }
            catch (ArgumentException e)
            {
                throw new JsonException(e.Message, e);
            }
            if (!added) throw new JsonException("A key appears twice in \"keys\".");
        }
        return index;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, HierarchyIndex<TKey> value, JsonSerializerOptions options)
    {
        var info = (JsonTypeInfo<TKey>)options.GetTypeInfo(typeof(TKey));
        var positions = new Dictionary<TKey, int>(value.Count);
        writer.WriteStartObject();
        writer.WriteStartArray(KeysName);
        foreach (TKey key in value.Descendants(null))
        {
            positions.Add(key, positions.Count);
            JsonSerializer.Serialize(writer, key, info);
        }
        writer.WriteEndArray();
        writer.WriteStartArray(ParentsName);
        foreach (TKey key in value.Descendants(null))
            writer.WriteNumberValue(value.ParentOf(key) is { } parent ? positions[parent] : -1);
        writer.WriteEndArray();
        writer.WriteEndObject();
    }
}
