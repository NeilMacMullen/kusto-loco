using Kusto.Language.Syntax;
using KustoLoco.Core.InternalRepresentation.Nodes.Expressions;
using KustoLoco.Core.InternalRepresentation.Nodes.Expressions.QueryOperators;

namespace KustoLoco.Core.InternalRepresentation;

internal partial class IRTranslator
{
    public override IRNode VisitSampleOperator(SampleOperator node)
    {
        var expression = (IRExpressionNode)node.Expression.Accept(this);
        return new IRSampleOperatorNode(expression, node.ResultType);
    }

    public override IRNode VisitConsumeOperator(ConsumeOperator node) =>
        new IRConsumeOperatorNode(node.ResultType);
}
