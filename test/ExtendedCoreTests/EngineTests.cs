using AwesomeAssertions;
using Kusto.Language;
using Kusto.Language.Syntax;
using KustoLoco.Core;
using KustoLoco.Core.Console;
using KustoLoco.Core.Settings;

namespace ExtendedCoreTests;

[TestClass]
public class EngineTests
{
    [TestMethod]
    public void FunctionsAreReportedAsImplemented()
    {
        var engine = new BabyKustoEngine(new NullConsole(), new KustoSettingsProvider());
        var functions = engine.GetImplementedFunctionList();
        //we should have a mix of implemented and not implemented functions
        functions.Any(f => f.Implemented).Should().BeTrue();
        functions.Any(f => !f.Implemented).Should().BeTrue();
    }

    [TestMethod]
    public void SpecificFunctionsAreReportedAsImplemented()
    {
        var engine = new BabyKustoEngine(new NullConsole(), new KustoSettingsProvider());
        var functions = engine.GetImplementedFunctionList();
        var xor =functions.Single(f => f.Name == "binary_xor");
        xor.Implemented.Should().BeTrue();
    }

    [TestMethod]
    public void QueryOperatorsReportTranslatorCoverage()
    {
        var engine = new BabyKustoEngine(new NullConsole(), new KustoSettingsProvider());
        var operators = engine.GetImplementedQueryOperatorList();

        operators.Single(o => o.Name == "where").Implemented.Should().BeTrue();
        operators.Single(o => o.Name == "evaluate").Implemented.Should().BeTrue();
        operators.Single(o => o.Name == "make-series").Implemented.Should().BeTrue();
        operators.Single(o => o.Name == "parse").Implemented.Should().BeFalse();
        operators.Single(o => o.Name == "parse-kv").Implemented.Should().BeFalse();
        operators.Single(o => o.Name == "reduce by").Implemented.Should().BeFalse();
        operators.Should().NotContain(o => o.Name == "BadQueryOperator");
    }

    [TestMethod]
    public void QueryOperatorAliasesShareTheReportedSyntax()
    {
        var where = KustoCode.Parse("T | where true").Syntax.GetFirstDescendant<QueryOperator>();
        var filter = KustoCode.Parse("T | filter true").Syntax.GetFirstDescendant<QueryOperator>();
        var sort = KustoCode.Parse("T | sort by x").Syntax.GetFirstDescendant<QueryOperator>();
        var order = KustoCode.Parse("T | order by x").Syntax.GetFirstDescendant<QueryOperator>();

        where.Should().BeOfType<FilterOperator>();
        filter.Should().BeOfType<FilterOperator>();
        sort.Should().BeOfType<SortOperator>();
        order.Should().BeOfType<SortOperator>();

        var engine = new BabyKustoEngine(new NullConsole(), new KustoSettingsProvider());
        var operators = engine.GetImplementedQueryOperatorList();
        operators.Single(o => o.Name == "where").Implemented.Should().BeTrue();
        operators.Single(o => o.Name == "sort").Implemented.Should().BeTrue();
    }
}
