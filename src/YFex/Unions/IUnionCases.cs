namespace YFex;

// Markers of generated unions (unions design, ⚑UN1, ⚑UN8). YFex.Unions.Generator writes the union for a
// `readonly partial struct` that lists one of them; the markers have no members.

/// <summary>
/// Declares a generated non-boxing union whose <c>default</c> holds no case: a switch over it needs a <c>null =&gt;</c>
/// arm (YFU0001). Use it when "not set" must be handled or refused: results, verdicts, fail-closed checks.
/// </summary>
/// <example><code>
/// public readonly partial struct Verdict : IUnionCases&lt;Allowed, Denied&gt;;
///
/// Verdict v = new Denied("no permission");
/// var text = v switch { Allowed => "ok", Denied d => d.Reason, null => "not decided" };
/// </code></example>
public interface IUnionCases<T1, T2>;

/// <inheritdoc cref="IUnionCases{T1, T2}"/>
public interface IUnionCases<T1, T2, T3>;

/// <inheritdoc cref="IUnionCases{T1, T2}"/>
public interface IUnionCases<T1, T2, T3, T4>;

/// <inheritdoc cref="IUnionCases{T1, T2}"/>
public interface IUnionCases<T1, T2, T3, T4, T5>;

/// <inheritdoc cref="IUnionCases{T1, T2}"/>
public interface IUnionCases<T1, T2, T3, T4, T5, T6>;

/// <inheritdoc cref="IUnionCases{T1, T2}"/>
public interface IUnionCases<T1, T2, T3, T4, T5, T6, T7>;

/// <inheritdoc cref="IUnionCases{T1, T2}"/>
public interface IUnionCases<T1, T2, T3, T4, T5, T6, T7, T8>;

/// <summary>
/// Declares a generated non-boxing union whose <c>default</c> is the case <typeparamref name="TDefault"/>: a switch
/// over it needs a <typeparamref name="TDefault"/> arm, which the compiler asks for (CS8509). Use it when <c>default</c>
/// means something real (no filter, pristine). <typeparamref name="TDefault"/> writes JSON <c>null</c> when it has a
/// converter that does; <see cref="DefaultCaseClassifier{TDefault}"/> reads <c>null</c> back as it.
/// </summary>
/// <example><code>
/// public readonly partial struct FieldState : IUnionCasesWithDefault&lt;Pristine, Valid, Invalid&gt;;
///
/// FieldState state = default;                // Pristine
/// var text = state switch { Pristine => "", Valid => "ok", Invalid i => i.Message };
/// </code></example>
public interface IUnionCasesWithDefault<TDefault, T1> where TDefault : struct;

/// <inheritdoc cref="IUnionCasesWithDefault{TDefault, T1}"/>
public interface IUnionCasesWithDefault<TDefault, T1, T2> where TDefault : struct;

/// <inheritdoc cref="IUnionCasesWithDefault{TDefault, T1}"/>
public interface IUnionCasesWithDefault<TDefault, T1, T2, T3> where TDefault : struct;

/// <inheritdoc cref="IUnionCasesWithDefault{TDefault, T1}"/>
public interface IUnionCasesWithDefault<TDefault, T1, T2, T3, T4> where TDefault : struct;

/// <inheritdoc cref="IUnionCasesWithDefault{TDefault, T1}"/>
public interface IUnionCasesWithDefault<TDefault, T1, T2, T3, T4, T5> where TDefault : struct;

/// <inheritdoc cref="IUnionCasesWithDefault{TDefault, T1}"/>
public interface IUnionCasesWithDefault<TDefault, T1, T2, T3, T4, T5, T6> where TDefault : struct;

/// <inheritdoc cref="IUnionCasesWithDefault{TDefault, T1}"/>
public interface IUnionCasesWithDefault<TDefault, T1, T2, T3, T4, T5, T6, T7> where TDefault : struct;
