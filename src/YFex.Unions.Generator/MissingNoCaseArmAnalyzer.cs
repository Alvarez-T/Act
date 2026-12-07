using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace YFex.Unions.Generator;

/// <summary>
/// YFU0001 (unions ⚑UN4, 01 §4): a switch expression over a union whose <c>default</c> holds no case must have an arm
/// for it, or it throws <c>SwitchExpressionException</c>; C# does not ask for one when the cases are not nullable.
/// An error on generated <c>IUnionCases</c> unions, a warning on hand-written <c>[Union]</c> structs declared in this
/// compilation whose <c>HasValue</c> can be false. <c>IUnionCasesWithDefault</c> unions need none: the compiler asks for
/// the default case (CS8509).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MissingNoCaseArmAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Diagnostics.MissingNoCaseArm);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(Analyze, OperationKind.SwitchExpression);
    }

    private static void Analyze(OperationAnalysisContext context)
    {
        var operation = (ISwitchExpressionOperation)context.Operation;
        if (operation.Value.Type is not INamedTypeSymbol { TypeKind: TypeKind.Struct } type) return;

        DiagnosticSeverity severity;
        if (Symbols.IsGeneratedUnion(type, out var withDefault))
        {
            if (withDefault) return;
            severity = DiagnosticSeverity.Error;
        }
        else if (IsHandWrittenUnion(type) && CanHoldNoCase(type, context.CancellationToken))
            severity = DiagnosticSeverity.Warning;
        else
            return;

        if (operation.Arms.Any(arm => arm.Guard is null && MatchesNoCase(arm.Pattern))) return;

        var location = operation.Syntax is SwitchExpressionSyntax syntax ? syntax.SwitchKeyword.GetLocation() : operation.Syntax.GetLocation();
        context.ReportDiagnostic(Diagnostic.Create(Diagnostics.MissingNoCaseArm, location, severity,
            additionalLocations: null, properties: null, type.ToDisplayString()));
    }

    private static bool MatchesNoCase(IPatternOperation pattern) => pattern switch
    {
        IConstantPatternOperation constant => constant.Value.ConstantValue is { HasValue: true, Value: null },
        IDiscardPatternOperation => true,
        IDeclarationPatternOperation declaration => declaration.MatchesNull,
        IBinaryPatternOperation { OperatorKind: BinaryOperatorKind.Or } or => MatchesNoCase(or.LeftPattern) || MatchesNoCase(or.RightPattern),
        IBinaryPatternOperation and => MatchesNoCase(and.LeftPattern) && MatchesNoCase(and.RightPattern),
        // `not Allowed` also matches "no case"; `not null` does not.
        INegatedPatternOperation negated => !(negated.Pattern is IConstantPatternOperation { Value.ConstantValue: { HasValue: true, Value: null } }),
        _ => false,
    };

    private static bool IsHandWrittenUnion(INamedTypeSymbol type)
        => Symbols.HasAttribute(type, Symbols.UnionAttribute) || Symbols.Implements(type, Symbols.IUnion);

    /// <summary>
    /// Declared here and <c>HasValue</c> is not simply <c>true</c> (a C# <c>union</c> declaration has no <c>HasValue</c>).
    /// Types from referenced assemblies are not checked: their <c>HasValue</c> body is not visible.
    /// </summary>
    private static bool CanHoldNoCase(INamedTypeSymbol type, System.Threading.CancellationToken cancellationToken)
    {
        if (!type.Locations.Any(l => l.IsInSource)) return false;
        var hasValue = type.GetMembers("HasValue").OfType<IPropertySymbol>().FirstOrDefault(p => !p.IsStatic);
        if (hasValue is null) return true;
        foreach (var reference in hasValue.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax(cancellationToken) is not PropertyDeclarationSyntax property) continue;
            var body = property.ExpressionBody?.Expression
                       ?? property.AccessorList?.Accessors.FirstOrDefault(a => a.IsKind(SyntaxKind.GetAccessorDeclaration)) switch
                       {
                           { ExpressionBody: { } arrow } => arrow.Expression,
                           { Body.Statements: { Count: 1 } statements } when statements[0] is ReturnStatementSyntax { Expression: { } returned } => returned,
                           _ => null,
                       };
            if (body is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.TrueLiteralExpression)) return false;
        }
        return true;
    }
}
