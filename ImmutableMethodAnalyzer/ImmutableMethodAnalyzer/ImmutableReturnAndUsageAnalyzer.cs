using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace ImmutableMethodAnalyzer;

/// <summary>
/// A diagnostic analyzer designed to enforce correct usage and return patterns
/// for methods marked with the "ImmutableMethod" attribute in C# code.
/// </summary>
/// <remarks>
/// The analyzer provides two main rules:
/// 1. Methods marked with the `ImmutableMethod` attribute must return the declaring type.
/// 2. The result of calling an immutable method should not be discarded; it must be used in the code.
/// These rules aim to ensure fluent and correct usage of immutable methods, reducing errors in
/// code bases that leverage immutable design patterns.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ImmutableReturnAndUsageAnalyzer : DiagnosticAnalyzer
{
    public const string AttributeShortName = "ImmutableMethod";

    public const string ReturnTypeRuleId = "IM0001";
    public const string UsageRuleId = "IM0002";

    private static readonly DiagnosticDescriptor ReturnTypeRule = new(
        id: ReturnTypeRuleId,
        title: "Immutable method must return the declaring type",
        messageFormat: "Method marked with ImmutableMethod must return the declaring type '{0}'",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description:
        "Methods annotated with ImmutableMethod should return the declaring type to enable fluent immutable usage.");

    private static readonly DiagnosticDescriptor UsageRule = new(
        id: UsageRuleId,
        title: "Result of immutable method should be used",
        messageFormat: "The result of immutable method '{0}' is not used",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Calls to methods annotated with ImmutableMethod should not discard the returned instance.");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(ReturnTypeRule, UsageRule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSymbolAction(AnalyzeMethodSymbol, SymbolKind.Method);
        context.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
    }

    private static bool HasImmutableMethodAttribute(ISymbol symbol)
    {
        foreach (var attr in symbol.GetAttributes())
        {
            var name = attr.AttributeClass?.Name;
            if (name is null) continue;
            if (string.Equals(name, AttributeShortName, StringComparison.Ordinal) ||
                string.Equals(name, AttributeShortName + "Attribute", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static void AnalyzeMethodSymbol(SymbolAnalysisContext context)
    {
        if (context.Symbol is not IMethodSymbol method)
            return;

        if (!HasImmutableMethodAttribute(method))
            return;

        // Ignore constructors, accessors, operators, etc.
        if (method.MethodKind != MethodKind.Ordinary)
            return;

        if (method.IsStatic)
            return;

        var containingType = method.ContainingType;
        var returnType = method.ReturnType;

        if (returnType is null || containingType is null)
            return;

        if (!SymbolEqualityComparer.Default.Equals(returnType, containingType))
        {
            // Try to place diagnostic on the return type syntax if available
            var location = method.Locations.FirstOrDefault();
            var syntaxRef = method.DeclaringSyntaxReferences.FirstOrDefault();
            if (syntaxRef != null)
            {
                var node = syntaxRef.GetSyntax(context.CancellationToken);
                if (node is MethodDeclarationSyntax mds)
                {
                    location = mds.ReturnType.GetLocation();
                }
            }

            var diagnostic = Diagnostic.Create(ReturnTypeRule, location,
                containingType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));
            context.ReportDiagnostic(diagnostic);
        }
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context)
    {
        if (context.Operation is not IInvocationOperation invocation)
            return;

        var target = invocation.TargetMethod;
        if (target is null)
            return;

        // If method returns void, nothing to use
        if (invocation.Type is null)
            return;

        // Only analyze methods that return their containing type (immutable pattern)
        if (!invocation.Type.Equals(invocation.Instance?.Type, SymbolEqualityComparer.IncludeNullability))
            return;


        // Determine if value is discarded. We flag when the invocation is a top-level expression statement.
        var parent = invocation.Parent;
        if (parent is IExpressionStatementOperation)
        {
            // Additional guard: ensure it is not part of an assignment like "+=" etc., but expression statement operation won't be assignment.
            var diagnostic = Diagnostic.Create(UsageRule, invocation.Syntax.GetLocation(), target.Name);
            context.ReportDiagnostic(diagnostic);
            return;
        }

        // Also check for conditional access where the outer expression is an expression statement, e.g., obj?.Update();
        if (parent is IConditionalAccessOperation cond && cond.Parent is IExpressionStatementOperation)
        {
            var diagnostic = Diagnostic.Create(UsageRule, invocation.Syntax.GetLocation(), target.Name);
            context.ReportDiagnostic(diagnostic);
        }
    }
}