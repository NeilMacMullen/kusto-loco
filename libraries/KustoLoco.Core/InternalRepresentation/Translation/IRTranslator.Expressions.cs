//
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Kusto.Language;
using Kusto.Language.Symbols;
using Kusto.Language.Syntax;
using Kusto.Language.Utils;
using KustoLoco.Core.Evaluation;
using KustoLoco.Core.Evaluation.BuiltIns;
using KustoLoco.Core.Evaluation.BuiltIns.Impl;
using KustoLoco.Core.Extensions;
using KustoLoco.Core.InternalRepresentation.Nodes.Expressions;
using KustoLoco.Core.InternalRepresentation.Nodes.Expressions.QueryOperators;
using KustoLoco.Core.InternalRepresentation.Nodes.Other;
using KustoLoco.Core.Util;

namespace KustoLoco.Core.InternalRepresentation;

internal partial class IRTranslator : DefaultSyntaxVisitor<IRNode>
{
    public override IRNode VisitBetweenExpression(BetweenExpression node)
    {
        var couple = node.Right.Accept(this)
            as IRExpressionCoupleNode;
        var signature = node.ReferencedSignature;

        var leftRange = couple!._left;
        var rightRange = couple._right;

        var parameterExpression = node.Left.Accept(this) as IRExpressionNode;

        //between used after datetime range thinks type is unknown...
        var irArguments = new[] { parameterExpression!, leftRange, rightRange };
        ApplyTypeCoercionsForBetween(irArguments);

        var overloadInfo = BuiltInOperators.GetOverload((OperatorSymbol)signature.Symbol,
            node.ResultType, irArguments);


        return new IRBuiltInScalarFunctionCallNode(signature,
            overloadInfo, new List<Parameter>(), IRListNode.From(irArguments), ScalarTypes.Bool);
    }

    /// <summary>
    /// For a "between" operator, we need to case all parameters to the type of thing we are considering
    /// which is expressed as the first argument 
    /// </summary>
    /// <param name="irArguments"></param>
    private static void ApplyTypeCoercionsForBetween(IRExpressionNode[] irArguments)

    {
        var desiredTargetType = irArguments[0].ResultType;
        //between has a "special" mode where you can supply a between (datetime, timespan) expression
        if (!desiredTargetType.IsNumeric())
            return;
        for (var i = 1; i < irArguments.Length; i++)
        {
            if (desiredTargetType.Simplify() != irArguments[i].ResultType.Simplify())
                irArguments[i] = new IRCastExpressionNode(irArguments[i], desiredTargetType);
        }
    }

    public IRNode VisitExpressionWithArray(Expression node, Expression left, ExpressionList right)
    {
        var signature = node.ReferencedSignature;
        var operatorName = SchemaDisplay.GetText(signature.Symbol);
        var parameterExpression = (IRExpressionNode)left.Accept(this);
        var elements = right.Expressions
            .OfType<SeparatedElement>()
            .Select(e => e.Element)
            .OfType<Expression>()
            .ToArray();

        var literalValues = new (TypeSymbol Type, object? Value)[elements.Length];
        for (var i = 0; i < elements.Length; i++)
        {
            if (!TryExtractLiteralValue(elements[i], out var value))
                throw new NotImplementedException(
                    $"Operator '{operatorName}' only supports literal values in the right-hand list, but found '{elements[i].ToString().Trim()}'.");
            literalValues[i] = (elements[i].ResultType.Simplify(), value);
        }

        JsonArray ja;
        var leftType = parameterExpression.ResultType.Simplify();
        if (leftType.IsStringOrArray())
        {
            var items = new string?[literalValues.Length];
            for (var i = 0; i < literalValues.Length; i++)
            {
                var (itemType, itemValue) = literalValues[i];
                if (itemType != ScalarTypes.String)
                    throw new InvalidOperationException(
                        $"Operator '{operatorName}' cannot compare left operand of type '{SchemaDisplay.GetText(parameterExpression.ResultType)}' with right operand element of type '{SchemaDisplay.GetText(itemType)}'.");
                items[i] = (string?)itemValue;
            }

            ja = JsonArrayHelper.From(items);
        }
        else if (leftType.IsNumeric())
        {
            var targetType = leftType == ScalarTypes.Int ? ScalarTypes.Long : leftType;
            foreach (var (itemType, _) in literalValues)
            {
                if (!itemType.IsNumeric())
                    throw new InvalidOperationException(
                        $"Operator '{operatorName}' cannot compare left operand of type '{SchemaDisplay.GetText(parameterExpression.ResultType)}' with right operand element of type '{SchemaDisplay.GetText(itemType)}'.");

                if (itemType == ScalarTypes.Real)
                    targetType = ScalarTypes.Real;
                else if (itemType == ScalarTypes.Decimal && targetType != ScalarTypes.Real)
                    targetType = ScalarTypes.Decimal;
            }

            if (targetType == ScalarTypes.Real)
            {
                var items = literalValues
                    .Select(v => v.Value is null ? (double?)null : Convert.ToDouble(v.Value, CultureInfo.InvariantCulture))
                    .ToArray();
                ja = JsonArrayHelper.From(items);
            }
            else if (targetType == ScalarTypes.Decimal)
            {
                var items = literalValues
                    .Select(v => v.Value is null ? (decimal?)null : Convert.ToDecimal(v.Value, CultureInfo.InvariantCulture))
                    .ToArray();
                ja = JsonArrayHelper.From(items);
            }
            else
            {
                var items = literalValues
                    .Select(v => v.Value is null ? (long?)null : Convert.ToInt64(v.Value, CultureInfo.InvariantCulture))
                    .ToArray();
                ja = JsonArrayHelper.From(items);
            }

            if (leftType != targetType)
                parameterExpression = new IRCastExpressionNode(parameterExpression, targetType);
        }
        else
        {
            throw new NotImplementedException(
                $"Operator '{operatorName}' is only supported for string and numeric left operands, not '{SchemaDisplay.GetText(parameterExpression.ResultType)}'.");
        }

        var str1 = new IRPreEvaluatedScalarExpressionNode(ja, DynamicArraySymbol.From("dynamic"));
        var irArguments = new[] { parameterExpression, str1 };
        var overloadInfo = BuiltInOperators.GetOverload((OperatorSymbol)signature.Symbol,
            node.ResultType, irArguments);
        ApplyTypeCoercions(irArguments, overloadInfo);
        return new IRBuiltInScalarFunctionCallNode(signature,
            overloadInfo, new List<Parameter>(), IRListNode.From(irArguments), ScalarTypes.Bool);
    }

    private static bool TryExtractLiteralValue(Expression element, out object? value)
    {
        if (element is LiteralExpression literal)
        {
            value = ExtractLiteralValue(literal);
            return true;
        }

        if (element is PrefixUnaryExpression prefix &&
            prefix.Expression is LiteralExpression operandLiteral &&
            (prefix.Kind == SyntaxKind.UnaryMinusExpression || prefix.Kind == SyntaxKind.UnaryPlusExpression))
        {
            var raw = ExtractLiteralValue(operandLiteral);
            if (prefix.Kind == SyntaxKind.UnaryPlusExpression)
            {
                value = raw;
                return true;
            }

            value = raw switch
            {
                null => null,
                int i => i == int.MinValue ? -(long)i : -i,
                long l => checked(-l),
                double d => -d,
                decimal m => -m,
                _ => null
            };
            return raw is null or int or long or double or decimal;
        }

        value = null;
        return false;
    }

    private static object? ExtractLiteralValue(LiteralExpression literal)
    {
        if (literal.ResultType == ScalarTypes.Real)
            return double.TryParse(literal.LiteralValueInfo.ValueText, CultureInfo.InvariantCulture, out var f)
                ? f
                : null;

        if (literal.ResultType == ScalarTypes.Decimal)
            return decimal.TryParse(literal.LiteralValueInfo.ValueText, CultureInfo.InvariantCulture, out var d)
                ? d
                : null;

        return literal.LiteralValue;
    }

    public override IRNode VisitInExpression(InExpression node) =>
        VisitExpressionWithArray(node, node.Left, node.Right);


    public override IRNode VisitHasAnyExpression(HasAnyExpression node) =>
        VisitExpressionWithArray(node, node.Left, node.Right);

    public override IRNode VisitHasAllExpression(HasAllExpression node) =>
        VisitExpressionWithArray(node, node.Left, node.Right);

    public override IRNode VisitSimpleNamedExpression(SimpleNamedExpression node) => node.Expression.Accept(this);

    //TODO - this is a nightmare.... there's an assumption that elementary Kusto types are reference equatable but it simply
//isn't true (or else we can't trust it to be so).  Really we want to compare only the important properties.
    public override IRNode VisitNameReference(NameReference node)
    {
        if (_rowScope != TableSymbol.Empty)
        {
            var index = FindRowScopeColumn(node.ReferencedSymbol, node.ResultType);
            if (index >= 0) return new IRRowScopeNameReferenceNode(node.ReferencedSymbol, node.ResultType, index);
        }

        // If we know more about this symbol, use this info.
        // This is useful when the NameReference we are visiting is a user-defined-function parameter,
        // in which case we need this additional information to ascertain if the data is e.g. scalar or columnar.
        // TODO: Do this right. Look-up by string from global scope is likely to produce wrong results in many cases.
        // Ideally we'd want to track argument to parameter variable symbols.
        return
            _inScopeSymbolInfos.TryGetValue(node.Name.SimpleName, out var resultKind)
                ? new IRNameReferenceNode(node.ReferencedSymbol, node.ResultType, resultKind)
                : new IRNameReferenceNode(node.ReferencedSymbol, node.ResultType);
    }

    private int FindRowScopeColumn(Symbol symbol, TypeSymbol type)
    {
        // Prefer the original symbol, but translation can recreate equivalent column symbols.
        var index = _rowScope.Members.IndexOf(symbol);
        if (index >= 0) return index;

        index = _rowScope.Members.FirstIndex(t =>
            t is ColumnSymbol column && column.Name == symbol.Name && column.Type == type);
        if (index >= 0) return index;

        // The parser can report an unknown type (for example, for a datetime range).
        // Only in that case, fall back to the first matching name; otherwise report no match.
        return type == ScalarTypes.Unknown
            ? _rowScope.Members.FirstIndex(t => t.Name == symbol.Name)
            : -1;
    }

    public override IRNode VisitLiteralExpression(LiteralExpression node)
    {
        //There appears to be a bug in KustoLanguage where the LiteralValue is parsed using the current culture for the real type
        if (node.ResultType == ScalarTypes.Real)
            return new IRLiteralExpressionNode(double.TryParse(node.LiteralValueInfo.ValueText,CultureInfo.InvariantCulture,out var f ) ?f :null, node.ResultType);

        if (node.ResultType == ScalarTypes.Decimal)
            return new IRLiteralExpressionNode(decimal.TryParse(node.LiteralValueInfo.ValueText, CultureInfo.InvariantCulture, out var f) ? f : null, node.ResultType);

        return new IRLiteralExpressionNode(node.LiteralValue, node.ResultType);
    }

    public override IRNode VisitDynamicExpression(DynamicExpression node)
    {
        var literalValue = (string)node.LiteralValue;
        try
        {
            var parsedValue = JsonNode.Parse(literalValue);
            return new IRLiteralExpressionNode(parsedValue, node.ResultType);
        }
        catch (JsonException)
        {
            throw new InvalidOperationException(
                $"A literal dynamic expression was provided that is valid in Kusto but doesn't conform to the stricter JSON parser used by KustoLoco. Please rewrite the literal expression to be properly formatted JSON (invalid input: \"{literalValue}\")");
        }
    }

    public override IRNode VisitPathExpression(PathExpression node)
    {
        var irExpression = (IRExpressionNode)node.Expression.Accept(this);

        return node.Selector is NameReference selectorName
            ? (IRNode)new IRMemberAccessNode(irExpression, selectorName.SimpleName, node.ResultType)
            : throw new InvalidOperationException(
                $"Expected path selector to be {TypeNameHelper.GetTypeDisplayName(typeof(NameReference))}, but found {TypeNameHelper.GetTypeDisplayName(node.Selector)}");
    }

    public override IRNode VisitElementExpression(ElementExpression node)
    {
        var irExpression = (IRExpressionNode)node.Expression.Accept(this);

        if (node.Selector is not BracketedExpression selector)
            throw new InvalidOperationException(
                $"Expected element selector to be {TypeNameHelper.GetTypeDisplayName(typeof(NameReference))}, but found {TypeNameHelper.GetTypeDisplayName(node.Selector)}");

        var selectorExpression = selector.Expression;

        if (selectorExpression is PrefixUnaryExpression pfxExpression)
        {
            //TODO HERE - this is a horrible hack to allow for negative array indices
            //surely there has to be a better way....
            var pvalue = pfxExpression.Accept(this) as IRUnaryExpressionNode;
            if (pvalue!.Expression is IRLiteralExpressionNode lit)
            {
                var v = (long)lit.Value!;
                var op = pvalue.Signature.Symbol.Name;
                if (op == Operators.UnaryMinus.Name) v = -v;
                return new IRArrayAccessNode(irExpression, (int)v, node.ResultType);
            }
        }

        if (selectorExpression is not LiteralExpression literalExpressionSelector)
            throw new InvalidOperationException(
                $"Expected element selector expression to be {TypeNameHelper.GetTypeDisplayName(typeof(LiteralExpression))}, but found {TypeNameHelper.GetTypeDisplayName(selector.Expression)}");

        var value = selectorExpression.Accept(this) as IRLiteralExpressionNode;
        if (value == null)
            throw new InvalidOperationException(
                $"Expected element selector expression to evaluate to {TypeNameHelper.GetTypeDisplayName(typeof(IRLiteralExpressionNode))}, but found {TypeNameHelper.GetTypeDisplayName(value)}");


        //support array access for dynamic objects
        if (value.Value is long index) return new IRArrayAccessNode(irExpression, (int)index, node.ResultType);


        return value.Value is not string stringValue
            ? throw new InvalidOperationException(
                $"Element selector expression evaluated to null or to an unexpected data type ({TypeNameHelper.GetTypeDisplayName(value.Value)})")
            : new IRMemberAccessNode(irExpression, stringValue, node.ResultType);
    }

    public override IRNode VisitCompoundStringLiteralExpression(CompoundStringLiteralExpression node) =>
        new IRLiteralExpressionNode(node.LiteralValue, node.ResultType);

    public override IRNode VisitPipeExpression(PipeExpression node)
    {
        var irExpression = (IRExpressionNode)node.Expression.Accept(this);
        var oldRowScope = _rowScope;
        _rowScope = (TableSymbol)irExpression.ResultType;
        try
        {
            var irOperator = (IRQueryOperatorNode)node.Operator.Accept(this);

            return new IRPipeExpressionNode(irExpression, irOperator, node.ResultType);
        }
        finally
        {
            _rowScope = oldRowScope;
        }
    }

    public override IRNode VisitBinaryExpression(BinaryExpression node)
    {
        var signature = node.ReferencedSignature;

        var irLeft = (IRExpressionNode)node.Left.Accept(this);
        var irRight = (IRExpressionNode)node.Right.Accept(this);

        var irArguments = new[] { irLeft, irRight };
        var overloadInfo = BuiltInOperators.GetOverload((OperatorSymbol)signature.Symbol,
            node.ResultType, irArguments);

        ApplyTypeCoercions(irArguments, overloadInfo);
        return new IRBinaryExpressionNode(signature, overloadInfo, irArguments[0], irArguments[1], node.ResultType);
    }

    public override IRNode VisitExpressionCouple(ExpressionCouple node)
    {
        var irLeft = (IRExpressionNode)node.First.Accept(this);
        var irRight = (IRExpressionNode)node.Second.Accept(this);

        return new IRExpressionCoupleNode(irLeft, irRight);
    }

    public override IRNode VisitPrefixUnaryExpression(PrefixUnaryExpression node)
    {
        var signature = node.ReferencedSignature;

        var irExpression = (IRExpressionNode)node.Expression.Accept(this);


        var irArguments = new[] { irExpression };
        var overloadInfo = BuiltInOperators.GetOverload((OperatorSymbol)signature.Symbol, node.ResultType, irArguments);

        ApplyTypeCoercions(irArguments, overloadInfo);
        return new IRUnaryExpressionNode(signature, overloadInfo, irExpression, node.ResultType);
    }

    public override IRNode VisitFunctionCallExpression(FunctionCallExpression node)
    {
        var signature = node.ReferencedSignature;
        var returnType = node.ResultType;

        var arguments = new Expression[node.ArgumentList.Expressions.Count];
        var irArguments = new IRExpressionNode[arguments.Length];
        for (var i = 0; i < arguments.Length; i++)
        {
            var argument = node.ArgumentList.Expressions[i].Element;
            arguments[i] = argument;
            irArguments[i] = (IRExpressionNode)argument.Accept(this);
        }

        var parameters = signature.GetArgumentParameters(arguments);

        var isUserFunction = signature.Declaration != null; // user functions have declarations
        if (isUserFunction)
        {
            var expansion = node.GetCalledFunctionBody();
            if (expansion == null)
                throw new InvalidOperationException(
                    $"Failed to get function expansion for {node.Name.SimpleName}.");

            var paramSymbols = new VariableSymbol[arguments.Length];
            for (var i = 0; i < parameters.Count; i++)
            {
                if (parameters[i].DeclaredTypes.Count != 1)
                    throw new InvalidOperationException(
                        $"Parameters with more than one declared type is not supported, found {parameters[i].DeclaredTypes.Count}.");

                paramSymbols[i] = new VariableSymbol(parameters[i].Name, parameters[i].DeclaredTypes.Single());
            }

            IRFunctionBodyNode irFunctionBody;
            {
                var nestedTranslator = new IRTranslator(_functions);
                for (var i = 0; i < arguments.Length; i++)
                {
                    // NOTE: For now we only support type coercions for scalars. Bad things may happen for tabular inputs, oh well...
                    if (irArguments[i].ResultType is ScalarSymbol &&
                        paramSymbols[i].Type.Simplify() != irArguments[i].ResultType.Simplify())
                        irArguments[i] = new IRCastExpressionNode(irArguments[i], paramSymbols[i].Type);

                    nestedTranslator.SetInScopeSymbolInfo(paramSymbols[i].Name, irArguments[i].ResultKind);
                }

                irFunctionBody = (IRFunctionBodyNode)expansion.Accept(nestedTranslator);
            }

            return new IRUserFunctionCallNode(signature, parameters, paramSymbols, irFunctionBody,
                IRListNode.From(irArguments), node.ResultType);
        }

        var functionSymbol = (FunctionSymbol)signature.Symbol;
        if (functionSymbol == Functions.PackAll)
        {
            irArguments = ExpandPackAllArguments(irArguments);
            parameters = BuildPackAllParameters(irArguments.Length);
        }

        if (FunctionFinder.TryGetOverload(_functions, functionSymbol, returnType, irArguments, parameters,
                out var functionOverload))
        {
            ApplyTypeCoercions(irArguments, functionOverload!);
            return new IRBuiltInScalarFunctionCallNode(signature, functionOverload!, parameters,
                IRListNode.From(irArguments), node.ResultType);
        }

        //try the int->long return type conversion for aggregate types 
        var types = returnType == ScalarTypes.Int
            ? new[] { ScalarTypes.Int, ScalarTypes.Long }
            : new[] { returnType };
        foreach (var expectedReturnType in types)
            if (BuiltInAggregates.TryGetOverload(functionSymbol, expectedReturnType, irArguments, parameters,
                    out var aggregateOverload))
            {
                if (!aggregateOverload!.PreserveRemainingArguments)
                {
                    irArguments = irArguments.Take(aggregateOverload.NumParametersToMatch).ToArray();
                    parameters = parameters.Take(aggregateOverload.NumParametersToMatch).ToList();
                }
                ApplyTypeCoercions(irArguments, aggregateOverload,
                    aggregateOverload.PreserveRemainingArguments ? aggregateOverload.NumParametersToMatch : int.MaxValue);
                return new IRAggregateCallNode(signature, aggregateOverload, parameters, IRListNode.From(irArguments),
                    expectedReturnType);
            }

        if (BuiltInWindowFunctions.TryGetOverload(functionSymbol, returnType, irArguments, parameters,
                out var windowFunctionOverload))
        {
            ApplyTypeCoercions(irArguments, windowFunctionOverload!);
            return new IRBuiltInWindowFunctionCallNode(signature, windowFunctionOverload!, parameters,
                IRListNode.From(irArguments), node.ResultType);
        }

        throw new InvalidOperationException(
            $"Function {functionSymbol.Name}{SchemaDisplay.GetText(functionSymbol)} is not implemented for arguments {string.Join(", ", arguments.Select(arg => SchemaDisplay.GetText(arg.ResultType)))}");
    }

    private static void ApplyTypeCoercions(IRExpressionNode[] irArguments, OverloadInfoBase overloadInfo,
        int maxArguments = int.MaxValue)

    {
        var loop = overloadInfo.RepeatParams;
        for (var i = 0; i < Math.Min(irArguments.Length, maxArguments); i++)
        {
            var p = loop ? 0 : i;
            if (overloadInfo.ParameterTypes[p].Simplify() != irArguments[i].ResultType.Simplify())
                //ideally we would never need to do type coercions since we'd generate
                //all possible overload variants
                irArguments[i] = new IRCastExpressionNode(irArguments[i], overloadInfo.ParameterTypes[p]);
        }
    }

    public override IRNode VisitMaterializeExpression(MaterializeExpression node)
    {
        var irExpression = (IRExpressionNode)node.Expression.Accept(this);
        return new IRMaterializeExpressionNode(irExpression, node.ResultType);
    }

    public override IRNode VisitParenthesizedExpression(ParenthesizedExpression node) => node.Expression.Accept(this);

    public override IRNode VisitDataTableExpression(DataTableExpression node)
    {
        var numColumns = node.Schema.Columns.Count;

        if (node.Values.Count % numColumns != 0)
            throw new InvalidOperationException(
                $"Expected number of values ({node.Values.Count}) to be a multiple of the number of columns ({numColumns}).");

        var data = new object?[node.Values.Count];
        for (var i = 0; i < node.Values.Count; i++)
        {
            var irLiteralExpression = node.Values[i].Element.Accept(this);
            if (irLiteralExpression is not IRLiteralExpressionNode literalExpression)
                throw new InvalidOperationException(
                    $"Expected literal expression in datatable values, found {TypeNameHelper.GetTypeDisplayName(irLiteralExpression)}.");

            // An untyped real literal in a decimal column is parsed as a double by VisitLiteralExpression.
            // Parse its original text as a decimal to avoid converting a binary approximation; if parsing
            // fails, retain the real value for the usual column conversion and error handling.
            if (((TableSymbol)node.ResultType).Columns[i % numColumns].Type.Simplify() == ScalarTypes.Decimal &&
                literalExpression.Value is double && node.Values[i].Element is LiteralExpression syntaxLiteral &&
                decimal.TryParse(syntaxLiteral.LiteralValueInfo.ValueText, NumberStyles.Float, CultureInfo.InvariantCulture, out var decimalValue))
            {
                data[i] = decimalValue;
            }
            else
            {
                data[i] = literalExpression.Value;
            }
        }

        return new IRDataTableExpression(data, node.ResultType);
    }

    public override IRNode VisitToScalarExpression(ToScalarExpression node)
    {
        var irExpression = (IRExpressionNode)node.Expression.Accept(this);
        return new IRToScalarExpressionNode(irExpression, node.ResultType);
    }

    // pack_all's source signature is (ignore_null_empty?: bool); the IR expansion appends
    // one (name, value) pair per row-scope column so a registered overload can resolve it.
    private IRExpressionNode[] ExpandPackAllArguments(IRExpressionNode[] irArguments)
    {
        var flag = irArguments.Length == 0
            ? new IRLiteralExpressionNode(false, ScalarTypes.Bool)
            : irArguments[0];

        var expanded = new List<IRExpressionNode>(1 + _rowScope.Members.Count * 2) { flag };
        for (var i = 0; i < _rowScope.Members.Count; i++)
        {
            if (_rowScope.Members[i] is not ColumnSymbol column) continue;
            expanded.Add(new IRLiteralExpressionNode(column.Name, ScalarTypes.String));
            expanded.Add(new IRRowScopeNameReferenceNode(column, column.Type, i));
        }
        return expanded.ToArray();
    }

    private static List<Parameter> BuildPackAllParameters(int argumentCount)
    {
        var parameters = new List<Parameter>(argumentCount) { new("ignore_null_empty", ScalarTypes.Bool) };
        for (var i = 1; i + 1 < argumentCount; i += 2)
        {
            parameters.Add(new Parameter("key", ScalarTypes.String));
            parameters.Add(new Parameter("value", ScalarTypes.Unknown));
        }
        return parameters;
    }
}
