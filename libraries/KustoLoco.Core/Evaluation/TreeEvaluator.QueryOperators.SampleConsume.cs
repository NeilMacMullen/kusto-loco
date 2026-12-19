using System;
using KustoLoco.Core.DataSource;
using KustoLoco.Core.InternalRepresentation.Nodes.Expressions.QueryOperators;

namespace KustoLoco.Core.Evaluation;

internal partial class TreeEvaluator
{
    public override EvaluationResult VisitConsumeOperator(IRConsumeOperatorNode node, EvaluationContext context)
    {
        if (context.Left != TabularResult.Empty)
            foreach (var _ in context.Left.Value.GetData()) {}
        return context.Left;
    }

    public override EvaluationResult VisitSampleOperator(IRSampleOperatorNode node, EvaluationContext context)
    {
        var countResult = (ScalarResult)node.Expression.Accept(this, context);
        var count = countResult.Value == null ? 0 : Convert.ToInt32(countResult.Value);
        return TabularResult.CreateWithVisualisation(
            new TakeResultTable(context.Left.Value, count),
            context.Left.VisualizationState);
    }
}
