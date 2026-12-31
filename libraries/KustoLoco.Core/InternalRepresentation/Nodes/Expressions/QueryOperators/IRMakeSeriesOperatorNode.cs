//
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using Kusto.Language.Symbols;

namespace KustoLoco.Core.InternalRepresentation.Nodes.Expressions.QueryOperators;

// make-series Aggregations [default=..] on Axis from From to To step Step by ByColumns: groups rows by ByColumns,
// bins the Axis at width Step, aggregates within each bucket, gap-fills empty buckets with the
// per-aggregate default, and returns one row per group whose Axis and aggregate columns are dynamic-array series.
internal class IRMakeSeriesOperatorNode : IRQueryOperatorNode
{
    public IRMakeSeriesOperatorNode(
        List<IRExpressionNode> aggregations,
        List<IRExpressionNode?> defaults,
        IRExpressionNode axis,
        IRExpressionNode from,
        IRExpressionNode to,
        IRExpressionNode step,
        List<IRExpressionNode> byColumns,
        bool stopInclusive,
        TypeSymbol resultType)
        : base(resultType)
    {
        Aggregations = aggregations ?? throw new ArgumentNullException(nameof(aggregations));
        Defaults = defaults ?? throw new ArgumentNullException(nameof(defaults));
        StopInclusive = stopInclusive;
        Axis = axis ?? throw new ArgumentNullException(nameof(axis));
        From = from ?? throw new ArgumentNullException(nameof(from));
        To = to ?? throw new ArgumentNullException(nameof(to));
        Step = step ?? throw new ArgumentNullException(nameof(step));
        ByColumns = byColumns ?? throw new ArgumentNullException(nameof(byColumns));

        _children = new List<IRNode>();
        _children.AddRange(aggregations);
        foreach (var defaultExpression in defaults)
            if (defaultExpression != null) _children.Add(defaultExpression);
        _children.Add(axis);
        _children.Add(from);
        _children.Add(to);
        _children.Add(step);
        _children.AddRange(byColumns);
    }

    private readonly List<IRNode> _children;

    public List<IRExpressionNode> Aggregations { get; }
    // A null node means no default clause; a present expression can itself evaluate to null.
    public List<IRExpressionNode?> Defaults { get; }
    public IRExpressionNode Axis { get; }
    public IRExpressionNode From { get; }
    public IRExpressionNode To { get; }
    public IRExpressionNode Step { get; }
    public List<IRExpressionNode> ByColumns { get; }
    // The alternate syntax bins with bin() and includes the bin containing stop; the main syntax uses bin_at()
    // and emits axis points strictly below 'to'.
    public bool StopInclusive { get; }

    public override int ChildCount => _children.Count;

    public override IRNode GetChild(int index) => _children[index];

    public override TResult Accept<TResult, TContext>(IRNodeVisitor<TResult, TContext> visitor, TContext context)
        => visitor.VisitMakeSeriesOperator(this, context);
}
