using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ImmutableMethodAnalyzer;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ImmutableUsageCodeFixProvider)), Shared]
public sealed class ImmutableUsageCodeFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        ImmutableArray.Create(ImmutableReturnAndUsageAnalyzer.UsageRuleId);

    public override FixAllProvider? GetFixAllProvider() => null;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = context.Diagnostics.First();
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root == null) return;

        var node = root.FindNode(diagnostic.Location.SourceSpan);

        // We expect an InvocationExpression location
        var invocation = node as InvocationExpressionSyntax ?? node?.FirstAncestorOrSelf<InvocationExpressionSyntax>();
        if (invocation == null) return;

        // The invocation should be the expression of an ExpressionStatement
        var exprStmt = invocation.FirstAncestorOrSelf<ExpressionStatementSyntax>();
        if (exprStmt == null) return;

        context.RegisterCodeFix(
            CodeAction.Create(
                title: "Use returned value",
                createChangedDocument: c => UseReturnValueAsync(context.Document, root, exprStmt, invocation, c),
                equivalenceKey: "UseReturnedValue"),
            diagnostic);
    }

    private static Task<Document> UseReturnValueAsync(Document document, SyntaxNode root,
        ExpressionStatementSyntax exprStmt, InvocationExpressionSyntax invocation, CancellationToken cancellationToken)
    {
        // Build: var _ = <invocation>;
        var varIdentifier = SyntaxFactory.IdentifierName("var");
        var underscore = SyntaxFactory.Identifier("_");
        var declarator = SyntaxFactory.VariableDeclarator(underscore)
            .WithInitializer(SyntaxFactory.EqualsValueClause(invocation));
        var variables = SyntaxFactory.SeparatedList(new[] { declarator });
        var declaration = SyntaxFactory.VariableDeclaration(varIdentifier, variables);
        var localDecl = SyntaxFactory.LocalDeclarationStatement(declaration)
            .WithTriviaFrom(exprStmt)
            .WithAdditionalAnnotations(Microsoft.CodeAnalysis.Formatting.Formatter.Annotation);

        var newRoot = root.ReplaceNode(exprStmt, localDecl);
        return Task.FromResult(document.WithSyntaxRoot(newRoot));
    }
}
