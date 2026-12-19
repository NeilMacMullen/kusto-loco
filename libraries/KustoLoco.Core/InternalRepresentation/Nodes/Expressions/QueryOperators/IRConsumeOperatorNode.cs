using Kusto.Language.Symbols;

namespace KustoLoco.Core.InternalRepresentation.Nodes.Expressions.QueryOperators;

internal class IRConsumeOperatorNode : IRQueryOperatorNode
{
    public IRConsumeOperatorNode(TypeSymbol resultType) : base(resultType) {}
    public override int ChildCount => 0;
    public override IRNode GetChild(int index) => throw new System.ArgumentOutOfRangeException(nameof(index));
    public override TResult Accept<TResult, TContext>(IRNodeVisitor<TResult, TContext> visitor, TContext context) =>
        visitor.VisitConsumeOperator(this, context);
    public override string ToString() => "ConsumeOperator";
}
