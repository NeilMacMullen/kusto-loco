using System;
using Kusto.Language.Symbols;

namespace KustoLoco.Core.InternalRepresentation.Nodes.Expressions.QueryOperators;

internal class IRSampleOperatorNode : IRQueryOperatorNode
{
    public IRSampleOperatorNode(IRExpressionNode expression, TypeSymbol resultType)
        : base(resultType) => Expression = expression ?? throw new ArgumentNullException(nameof(expression));

    public IRExpressionNode Expression { get; }
    public override int ChildCount => 1;
    public override IRNode GetChild(int index) => index switch
    {
        0 => Expression,
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };
    public override TResult Accept<TResult, TContext>(IRNodeVisitor<TResult, TContext> visitor, TContext context) =>
        visitor.VisitSampleOperator(this, context);
    public override string ToString() => "SampleOperator";
}
