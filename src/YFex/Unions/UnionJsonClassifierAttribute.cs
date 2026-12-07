using System.Diagnostics.CodeAnalysis;

namespace YFex;

/// <summary>
/// Names the JSON classifier of every generated union declared through a library marker: an interface that extends
/// <see cref="IUnionCases{T1, T2}"/> or <see cref="IUnionCasesWithDefault{TDefault, T1}"/>. <c>[JsonUnion]</c> cannot go
/// on an interface, so the union generator reads this attribute instead and puts
/// <c>[JsonUnion(TypeClassifier = typeof(C))]</c> on each union and <c>new C()</c> in the assembly's
/// <c>GeneratedUnions</c> resolver (unions ⚑UN14).
/// </summary>
/// <remarks>
/// The classifier is a public <c>JsonTypeClassifierFactory</c> with a public parameterless constructor, reachable from
/// the assemblies that declare the unions (YFU0007 otherwise). The nearest marker with this attribute wins; a
/// <c>[JsonUnion]</c> written on the union itself wins over it. Without either, a union with a default case gets
/// <see cref="DefaultCaseClassifier{TDefault}"/> and one without gets System.Text.Json's built-in classifier.
/// </remarks>
/// <example><code>
/// [UnionJsonClassifier(typeof(FilterKeyClassifier))]
/// public interface IFilterUnion&lt;T1, T2&gt; : IUnionCasesWithDefault&lt;NoFilter, T1, T2&gt;;
///
/// // in an app: the union generator adds [JsonUnion(TypeClassifier = typeof(FilterKeyClassifier))]
/// public readonly partial struct SellerFilter : IFilterUnion&lt;ActorFilter, ValueSet&lt;ActorReference&gt;&gt;;
/// </code></example>
/// <param name="classifier">The <c>JsonTypeClassifierFactory</c> type.</param>
[AttributeUsage(AttributeTargets.Interface, Inherited = false)]
public sealed class UnionJsonClassifierAttribute(
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type classifier) : Attribute
{
    /// <summary>The <c>JsonTypeClassifierFactory</c> type the union generator uses for the marker's unions.</summary>
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    public Type Classifier { get; } = classifier ?? throw new ArgumentNullException(nameof(classifier));
}
