using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

foreach (string path in args)
{
    var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(path), path: path);
    foreach (var node in tree.GetRoot().DescendantNodes())
    {
        switch (node)
        {
            case ConditionalExpressionSyntax conditional when conditional.Ancestors().OfType<ConditionalExpressionSyntax>().Any():
                Report(conditional.QuestionToken, "MGCS001", "Extraire le ternaire imbriqué.");
                break;
            case BinaryExpressionSyntax binary when IsLogical(binary) && IsRoot(binary) && CountOperators(binary) > 3:
                Report(binary.OperatorToken, "MGCS002", "Au-delà de trois && ou ||, nommer les conditions ou utiliser des gardes.");
                break;
            case IfStatementSyntax { Else: { } alternative } branch when Exits(branch.Statement):
                Report(alternative.ElseKeyword, "MGCS003", "Supprimer le else après une sortie.");
                break;
        }
    }
}

static bool IsLogical(SyntaxNode? node) =>
    node is BinaryExpressionSyntax binary && (binary.IsKind(SyntaxKind.LogicalAndExpression) ||
        binary.IsKind(SyntaxKind.LogicalOrExpression));

static bool IsRoot(BinaryExpressionSyntax binary) =>
    !IsLogical(binary.Ancestors().FirstOrDefault(parent => parent is not ParenthesizedExpressionSyntax));

static int CountOperators(ExpressionSyntax expression) => expression switch
{
    ParenthesizedExpressionSyntax group => CountOperators(group.Expression),
    BinaryExpressionSyntax binary when IsLogical(binary) => 1 + CountOperators(binary.Left) + CountOperators(binary.Right),
    _ => 0
};

static bool Exits(StatementSyntax statement)
{
    if (statement is BlockSyntax block)
        return block.Statements.Count > 0 && Exits(block.Statements.Last());
    return statement is ReturnStatementSyntax or ThrowStatementSyntax or ContinueStatementSyntax or BreakStatementSyntax;
}

static void Report(SyntaxToken token, string code, string message)
{
    var location = token.GetLocation().GetLineSpan();
    var position = location.StartLinePosition;
    Console.Error.WriteLine($"{location.Path}({position.Line + 1},{position.Character + 1}): error {code}: {message}");
    Environment.ExitCode = 1;
}
