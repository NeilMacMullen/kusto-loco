using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using AwesomeAssertions;
using Kusto.Language.Symbols;
using KustoLoco.Core;
using Lokql.Engine.Commands;
using lokqlDxComponentsTests.Fixtures;

namespace lokqlDxComponentsTests;

public class AutocompletionTest
{
    [AvaloniaTheory]
    [InlineData("requests", "name", "string", true)]
    [InlineData("requests", "duration", "real", false)]
    [InlineData("requests", "success", "bool", false)]
    [InlineData("requests", "timestamp", "datetime", false)]
    [InlineData("traces", "severityLevel", "int", false)]
    public async Task KustoCompletion_AppInsightsColumnsSuggestTypeAppropriateOperators(
        string table, string column, string type, bool supportsContains)
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.SetSchema(CommandProcessor.Default().GetRegisteredSchema());
        var code = f.ResourceProvider.GetCompletionCode("", ".appinsights resource");
        code.Globals.Database.Tables.Single(t => t.Name == table)
            .Columns.Single(c => c.Name == column).Type.Name.Should().Be(type);
        f.Editor.Text = $".appinsights resource\n{table} | where {column}";
        f.Editor.CaretOffset = f.Editor.Text.Length;

        await f.Editor.TextArea.Type(" ");
        await f.CompletionWindow.ShouldEventuallySatisfy(c => c.IsOpen.Should().BeTrue());
        var operators = f.CompletionWindow.GetCurrentCompletionListEntries().Select(x => x.Text);
        operators.Should().Contain(type == "bool" ? "and" : "==");
        if (type is "real" or "int" or "datetime")
            operators.Should().Contain(">");
        if (supportsContains)
            operators.Should().Contain("contains");
        else
            operators.Should().NotContain("contains");
    }

    [Fact]
    public void AppInsightsSchema_AllColumnsHaveRecognizedTypes()
    {
        var schema = CommandProcessor.Default().GetRegisteredSchema()
            .Where(line => line.Command == ".appinsights").ToArray();
        schema.Should().NotBeEmpty();
        foreach (var column in schema)
        {
            column.Type.Should().NotBeNullOrWhiteSpace($"{column.Table}.{column.Column} needs a type");
            ScalarTypes.GetSymbol(column.Type).Should().NotBeNull(
                $"{column.Table}.{column.Column} must have a recognized KQL type");
        }
    }

    [AvaloniaTheory]
    [InlineData(".appinsights resource 1d\n", "")]
    [InlineData(".appinsights resource 1d\n\n", "")]
    [InlineData("", ".appinsights resource 1d")]
    public async Task KustoCompletion_UsesRegisteredCommandSchema(string prefix, string context)
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.SetSchema(CommandProcessor.Default().GetRegisteredSchema());
        f.ResourceProvider.CompletionContext = context;
        f.Editor.Text = prefix + "requests | project operatio";
        f.Editor.CaretOffset = f.Editor.Text.Length;

        await f.Editor.TextArea.Type("n");
        await f.CompletionWindow.ShouldEventuallySatisfy(c =>
            c.GetCurrentCompletionListEntries().Select(x => x.Text).Should().Contain("operation_Name"));
    }

    [AvaloniaFact]
    public async Task KustoCompletion_SuggestsRegisteredTablesBeforeCommandExecution()
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.SetSchema(CommandProcessor.Default().GetRegisteredSchema());
        f.Editor.Text = ".appinsights resource 1d\nreques";
        f.Editor.CaretOffset = f.Editor.Text.Length;

        await f.Editor.TextArea.Type("t");
        await f.CompletionWindow.ShouldEventuallySatisfy(c =>
            c.GetCurrentCompletionListEntries().Select(x => x.Text).Should().Contain("requests"));
    }

    [AvaloniaTheory]
    [InlineData("print '.appinsights'\n\n")]
    [InlineData(".appinsights-other resource\n")]
    [InlineData("")]
    public async Task KustoCompletion_DoesNotUseUninvokedCommandSchema(string prefix)
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.SetSchema(CommandProcessor.Default().GetRegisteredSchema());
        f.Editor.Text = prefix + "reques";
        f.Editor.CaretOffset = f.Editor.Text.Length;

        await f.Editor.TextArea.Type("t");
        f.CompletionWindow.GetCurrentCompletionListEntries().Select(x => x.Text).Should().NotContain("requests");
    }

    [AvaloniaFact]
    public async Task KustoCompletion_RegisteredSchemaPreservesLoadedTables()
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.SetSchema(CommandProcessor.Default().GetRegisteredSchema());
        f.ResourceProvider.QueryContext.AddTable(TableBuilder.CreateEmpty("requests", 0)
            .WithColumn<string>("LoadedColumn", []));
        f.Editor.Text = ".appinsights resource 1d\nrequests | project LoadedColum";
        f.Editor.CaretOffset = f.Editor.Text.Length;

        await f.Editor.TextArea.Type("n");
        await f.CompletionWindow.ShouldEventuallySatisfy(c =>
            c.GetCurrentCompletionListEntries().Select(x => x.Text).Should().Contain("LoadedColumn"));
    }

    [AvaloniaTheory]
    [InlineData(PhysicalKey.Enter)]
    [InlineData(PhysicalKey.Tab)]
    public async Task KustoCompletion_AcceptingProjectImmediatelySuggestsColumns(PhysicalKey acceptKey)
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.QueryContext.AddTable(TableBuilder.CreateEmpty("Traffic", 0)
            .WithColumn<string>("ClientAddress", []));

        await f.Editor.TextArea.Type("Traffic | project");
        await f.CompletionWindow.ShouldEventuallySatisfy(c =>
            c.GetCurrentCompletionListEntries().Select(x => x.Text).Should().Contain("project"));
        await f.Editor.TextArea.Press(acceptKey);

        f.Editor.Text.Should().Be("Traffic | project ");
        await f.CompletionWindow.ShouldEventuallySatisfy(c =>
            c.GetCurrentCompletionListEntries().Select(x => x.Text).Should().Contain("ClientAddress"));
        await f.Editor.TextArea.Press(PhysicalKey.Enter);
        f.Editor.Text.Should().Be("Traffic | project ClientAddress");
        f.CompletionWindow.IsOpen.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData("")]
    [InlineData("\r\n\r\nprint 'another query'")]
    public async Task KustoCompletion_AfterSummarizeBy_PlacesCaretAtInsertedText(string suffix)
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.QueryContext.AddTable(TableBuilder.CreateEmpty("data", 0)
            .WithColumn<DateTime>("Timestamp", [])
            .WithColumn<string>("Category", []));
        var prefix = ".drknow arla-all allcontacts\r\ndata | where Timestamp > ago(3d)\r\n| summarize count() by";
        f.Editor.Text = prefix + suffix;
        f.Editor.CaretOffset = prefix.Length;

        await f.Editor.TextArea.Type(" ");
        await f.CompletionWindow.ShouldEventuallySatisfy(c => c.IsOpen.Should().BeTrue());
        await f.Editor.TextArea.Press(PhysicalKey.Enter);
        f.Editor.Text.Should().Be(prefix + " Category" + suffix);
        f.Editor.CaretOffset.Should().Be((prefix + " Category").Length);
    }

    [AvaloniaFact]
    public async Task KustoCompletion_SuggestsAndInsertsTableWithoutPrompt()
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.QueryContext.AddTable(TableBuilder.CreateEmpty("TrafficEvents", 0));

        await f.Editor.TextArea.Type("Traff");
        await f.CompletionWindow.ShouldEventuallySatisfy(c =>
            c.GetCurrentCompletionListEntries().Select(x => x.Text).Should().Contain("TrafficEvents"));
        await f.Editor.TextArea.Press(PhysicalKey.Enter);
        await f.Editor.ShouldEventuallySatisfy(x => x.Text.Should().Be("TrafficEvents\n| "));
    }

    [AvaloniaFact]
    public async Task KustoCompletion_UsesColumnsFromPipeline()
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.QueryContext.AddTable(TableBuilder.CreateEmpty("Traffic", 0)
            .WithColumn<string>("ClientAddress", []));

        await f.Editor.TextArea.Type("Traffic | where Clie");
        await f.CompletionWindow.ShouldEventuallySatisfy(c =>
            c.GetCurrentCompletionListEntries().Select(x => x.Text).Should().Contain("ClientAddress"));
        await f.Editor.TextArea.Press(PhysicalKey.Enter);
        await f.Editor.ShouldEventuallySatisfy(x => x.Text.Should().Be("Traffic | where ClientAddress "));
    }

    [AvaloniaFact]
    public async Task KustoCompletion_DoesNotOpenInsideDotCommand()
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.QueryContext.AddTable(TableBuilder.CreateEmpty("TrafficEvents", 0));

        await f.Editor.TextArea.Type(".unknown Traff");
        f.CompletionWindow.IsOpen.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(".unknown [")]
    [InlineData(".unknown ?")]
    [InlineData(".unknown @")]
    public async Task LegacyKqlTriggers_DoNotOpenInsideDotCommands(string input)
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.KqlFunctionEntries = [new("example")];
        f.ResourceProvider.SetSchema([new() { Table = "example", Column = "example", Command = "" }]);

        await f.Editor.TextArea.Type(input);
        f.CompletionWindow.IsOpen.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task KustoCompletion_UsesPreQueryLetDeclarations()
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.CompletionContext = ".set thing value\nlet LocalThreshold = 10;";
        await f.Editor.TextArea.Type("print LocalThres");
        await f.CompletionWindow.ShouldEventuallySatisfy(c =>
            c.GetCurrentCompletionListEntries().Select(x => x.Text).Should().Contain("LocalThreshold"));
    }

    [AvaloniaFact]
    public async Task KustoCompletion_DoesNotOpenInStringLiteral()
    {
        var f = new AutocompletionTestFixture();
        f.Editor.Text = "print 'abxx'";
        f.Editor.CaretOffset = "print 'ab".Length;
        await f.Editor.TextArea.Type("c");
        f.CompletionWindow.IsOpen.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task KustoCompletion_InsertsFunctionWithCaretInArguments()
    {
        var f = new AutocompletionTestFixture();
        await f.Editor.TextArea.Type("print isempt");
        await f.CompletionWindow.ShouldEventuallySatisfy(c =>
            c.GetCurrentCompletionListEntries().Select(x => x.Text).Should().Contain("isempty"));
        await f.Editor.TextArea.Press(PhysicalKey.Enter);
        f.Editor.Text.Should().Be("print isempty()");
        f.Editor.CaretOffset.Should().Be("print isempty(".Length);
    }

    [AvaloniaFact]
    public async Task KustoCompletion_UsesInterpolatedTableAndPreservesVariable()
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.QueryContext.AddTable(TableBuilder.CreateEmpty("Traffic", 0)
            .WithColumn<string>("ClientAddress", []));
        f.ResourceProvider.Interpolate = text => text.Replace("$table", "Traffic");

        await f.Editor.TextArea.Type("$table | where Clie");
        await f.CompletionWindow.ShouldEventuallySatisfy(c =>
            c.GetCurrentCompletionListEntries().Select(x => x.Text).Should().Contain("ClientAddress"));
        await f.Editor.TextArea.Press(PhysicalKey.Enter);
        await f.Editor.ShouldEventuallySatisfy(x => x.Text.Should().Be("$table | where ClientAddress "));
    }

    [AvaloniaFact]
    public async Task KustoCompletion_UsesOnlyCurrentQueryBlock()
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.QueryContext.AddTable(TableBuilder.CreateEmpty("Traffic", 0)
            .WithColumn<string>("ClientAddress", []));
        f.ResourceProvider.CompletionContext = ".set thing value\n";
        f.Editor.Text = ".unknown stuff\nTraffic | where Cli";
        f.Editor.CaretOffset = f.Editor.Text.Length;

        await f.Editor.TextArea.Type("e");
        await f.CompletionWindow.ShouldEventuallySatisfy(c =>
            c.GetCurrentCompletionListEntries().Select(x => x.Text).Should().Contain("ClientAddress"));
    }

    [AvaloniaFact]
    public async Task KustoCompletion_ReplacesRestOfWordAtCaret()
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.QueryContext.AddTable(TableBuilder.CreateEmpty("Traffic", 0)
            .WithColumn<string>("ClientAddress", []));
        f.Editor.Text = "Traffic | where Clixxx == 'test'";
        f.Editor.CaretOffset = "Traffic | where Cli".Length;

        await f.Editor.TextArea.Type("e");
        await f.CompletionWindow.ShouldEventuallySatisfy(c =>
            c.GetCurrentCompletionListEntries().Select(x => x.Text).Should().Contain("ClientAddress"));
        await f.Editor.TextArea.Press(PhysicalKey.Enter);
        await f.Editor.ShouldEventuallySatisfy(x => x.Text.Should().Be("Traffic | where ClientAddress == 'test'"));
    }

    [AvaloniaFact]
    public async Task Settings_ParenthesizedExpansionPreservesPrefix()
    {
        var f = new AutocompletionTestFixture
        {
            ResourceProvider = { SettingNames = [new("example")] }
        };
        await f.Editor.TextArea.Type("$(exa");
        await f.CompletionWindow.ShouldEventuallySatisfy(x => x.IsOpen.Should().BeTrue());
        await f.Editor.TextArea.Press(PhysicalKey.Enter);
        await f.Editor.ShouldEventuallySatisfy(x => x.Text.Should().Be("$(example"));
    }

    [AvaloniaFact]
    public async Task Settings_EscapedDollarDoesNotSuggestVariables()
    {
        var f = new AutocompletionTestFixture
        {
            ResourceProvider = { SettingNames = [new("example")] }
        };
        await f.Editor.TextArea.Type("$$(exa");
        f.CompletionWindow.IsOpen.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task GeneralCompletionBehavior_ObviousNonmatch_ClosesWindow()
    {
        var f = new AutocompletionTestFixture
        {
            ResourceProvider =
            {
                InternalCommands = [new("abc"), new("def")]
            }
        };


        await f.Editor.TextArea.Type(".xyz");

        await f.CompletionWindow.ShouldEventuallySatisfy(x => x.IsOpen.Should().BeFalse());
    }

    [AvaloniaTheory]
    [InlineData(".ab", new[] { "abc" })]
    [InlineData(".de", new[] { "def" })]
    public async Task GeneralCompletionBehavior_PartialMatch_RemovesIrrelevantResults(string input, string[] expected)
    {
        var f = new AutocompletionTestFixture
        {
            ResourceProvider =
            {
                InternalCommands = [new("abc"), new("def")]
            }
        };


        await f.Editor.TextArea.Type(input);

        await f.CompletionWindow.ShouldEventuallySatisfy(c => c
            .GetCurrentCompletionListEntries()
            .Select(x => x.Text)
            .Should()
            .BeEquivalentTo(expected)
        );
    }

    [AvaloniaFact]
    public async Task Commands_PreservesPrefixOnInsertion()
    {
        var f = new AutocompletionTestFixture
        {
            ResourceProvider =
            {
                InternalCommands = [new("abc")]
            }
        };


        await f.Editor.TextArea.Type(".ab");
        await f.CompletionWindow.ShouldEventuallySatisfy(x =>
            x.IsOpen.Should().BeTrue()
        );
        await f.Editor.TextArea.Press(PhysicalKey.Enter);
        await f.Editor.ShouldEventuallySatisfy(x => x.Text.Should().Be(".abc"));
    }


    [AvaloniaFact]
    public async Task KqlOperators_PrependsSpaceOnInsertion()
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.QueryContext.AddTable(TableBuilder.CreateEmpty("traffic", 0));


        await f.Editor.TextArea.Type("traffic |sum");

        await f.CompletionWindow.ShouldEventuallySatisfy(x =>
            x.IsOpen.Should().BeTrue()
        );

        await f.Editor.TextArea.Press(PhysicalKey.Enter);
        await f.Editor.ShouldEventuallySatisfy(x => x.Text.Should().StartWith("traffic | summarize"));
    }

    [AvaloniaFact]
    public async Task KqlFunctions_RemovesPrefixOnInsertion()
    {
        var f = new AutocompletionTestFixture
        {
            ResourceProvider =
            {
                KqlFunctionEntries =
                [
                    new("setting1")
                ]
            }
        };


        await f.Editor.TextArea.Type("?sett");

        await f.CompletionWindow.ShouldEventuallySatisfy(x =>
            x.IsOpen.Should().BeTrue()
        );

        await f.Editor.TextArea.Press(PhysicalKey.Enter);
        await f.Editor.ShouldEventuallySatisfy(x => x.Text.Should().Be("setting1"));
    }

    [AvaloniaFact]
    public async Task TableCompletion_RemovesPrefixOnInsertion()
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.SetSchema([
                new()
                {
                    Table = "abc",
                    Command = "",
                    Column = "ghi"
                }
            ]
        );


        await f.Editor.TextArea.Type("[ab");

        await f.CompletionWindow.ShouldEventuallySatisfy(x =>
            x.IsOpen.Should().BeTrue()
        );

        await f.Editor.TextArea.Press(PhysicalKey.Enter);
        await f.Editor.ShouldEventuallySatisfy(x => x.Text.Should().Be("abc"));
    }

    [AvaloniaFact]
    public async Task ColumnCompletion_RemovesPrefixOnInsertion()
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.SetSchema([
                new()
                {
                    Table = "abc",
                    Command = "",
                    Column = "ghi"
                }
            ]
        );


        await f.Editor.TextArea.Type("abc @gh");

        await f.CompletionWindow.ShouldEventuallySatisfy(x =>
            x.IsOpen.Should().BeTrue()
        );

        await f.Editor.TextArea.Press(PhysicalKey.Enter);
        await f.Editor.ShouldEventuallySatisfy(x => x.Text.Should().Be("abc ghi"));
    }

    [AvaloniaTheory]
    [InlineData("table1 @", new[] { "t1_o1" })]
    [InlineData("table2 @", new[] { "t2_o1", "t2_o2" })]
    public async Task ColumnCompletion_ConstrainsColumnOptionsToMatchingTable(string input, string[] expected)
    {
        var f = new AutocompletionTestFixture();
        f.ResourceProvider.SetSchema([
                new()
                {
                    Table = "table1",
                    Command = "",
                    Column = "t1_o1"
                },
                new()
                {
                    Table = "table2",
                    Command = "",
                    Column = "t2_o1"
                },
                new()
                {
                    Table = "table2",
                    Command = "",
                    Column = "t2_o2"
                }
            ]
        );


        await f.Editor.TextArea.Type(input);
        await f.Editor.ShouldEventuallySatisfy(x => x.Text.Should().Be(input));
        await f.CompletionWindow.ShouldEventuallySatisfy(c => c
            .GetCurrentCompletionListEntries()
            .Select(x => x.Text)
            .Should()
            .BeEquivalentTo(expected)
        );
    }

    [AvaloniaFact]
    public async Task Settings_PreservesPrefixOnInsertion()
    {
        var f = new AutocompletionTestFixture
        {
            ResourceProvider =
            {
                SettingNames = [new("abc")]
            }
        };


        await f.Editor.TextArea.Type("$ab");
        await f.CompletionWindow.ShouldEventuallySatisfy(x =>
            x.IsOpen.Should().BeTrue()
        );
        await f.Editor.TextArea.Press(PhysicalKey.Enter);
        await f.Editor.ShouldEventuallySatisfy(x => x.Text.Should().Be("$abc"));
    }

    [AvaloniaFact]
    public async Task PathCompletion_ExcludesUnsupportedExtensionsButAlwaysIncludesDirectories()
    {
        var f = new AutocompletionTestFixture();
        var data = new List<string>
        {
            "/folder1",
            "/file1.txt",
            "/file2.json",
        };
        f.SetFileSystemData(data);

        f.ResourceProvider._intellisenseClient.SetInternalCommands([
                new()
                {
                    Name = "load",
                    SupportedExtensions = [".json"],
                    SupportsFiles = true
                }
            ]
        );


        await f.Editor.TextArea.Type(".load /");

        await f.CompletionWindow.ShouldEventuallySatisfy(c => c
            .GetCurrentCompletionListEntries()
            .Select(x => x.Text)
            .Should()
            .BeEquivalentTo("folder1", "file2.json")
        );
    }

    [AvaloniaFact]
    public async Task PathCompletion_EraseWithinWord_WindowRemainsOpen()
    {
        var f = new AutocompletionTestFixture();
        var data = new List<string>
        {
            "/folder1/myFolder11"
        };
        f.SetFileSystemData(data);

        f.ResourceProvider._intellisenseClient.SetInternalCommands([
                new()
                {
                    Name = "load",
                    SupportedExtensions = [],
                    SupportsFiles = true
                }
            ]
        );

        var initialText = ".load /folder1";
        var numCharsToErase = "er1".Length;
        var afterErase = ".load /fold";


        await f.Editor.TextArea.Type(initialText);
        await f.Editor.ShouldEventuallySatisfy(x => x.Text.Should().Be(initialText));
        await f.Editor.TextArea.Erase(numCharsToErase);
        await f.Editor.ShouldEventuallySatisfy(x => x.Text.Should().Be(afterErase));
        f.CompletionWindow.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task PathCompletion_EraseUntilSecondSeparator_RemainsOpen()
    {
        var f = new AutocompletionTestFixture();
        var data = new List<string>
        {
            "/tmp/rag_s1.json"
        };
        f.SetFileSystemData(data);

        f.ResourceProvider._intellisenseClient.SetInternalCommands([
                new()
                {
                    Name = "load",
                    SupportedExtensions = [],
                    SupportsFiles = true
                }
            ]
        );



        var initialText = ".load /tmp/rag_s1.json";
        var numCharsToErase = "ag_s1.json".Length;
        var afterErase = ".load /tmp/r";


        await f.Editor.TextArea.Type(initialText);
        await f.Editor.ShouldEventuallySatisfy(x => x.Text.Should().Be(initialText));
        await f.Editor.TextArea.Erase(numCharsToErase);
        await f.Editor.ShouldEventuallySatisfy(x => x.Text.Should().Be(afterErase));
        f.CompletionWindow.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task PathCompletion_Defocus_ProducesSameOutputAsUninterrupted()
    {
        var res1 = await SubTest(false);
        var res2 = await SubTest(true);

        res1.Should().Contain("rag_s1.json");
        res1.Should().BeEquivalentTo(res2);
        return;

        async Task<IEnumerable<string>> SubTest(bool loseFocus)
        {
            var f = new AutocompletionTestFixture();
            var data = new List<string> { "/tmp/rag_s1.json", "/tmp/log_wpf.txt" };
            f.SetFileSystemData(data);

            f.ResourceProvider._intellisenseClient.SetInternalCommands([new() { Name = "load", SupportedExtensions = [], SupportsFiles = true }]);

            await f.Editor.TextArea.Type(".load /tmp/ra");
            await f.Editor.ShouldEventuallySatisfy(x => x.Text.Should().Be(".load /tmp/ra"));
            await f.CompletionWindow.ShouldEventuallySatisfy(x => x.IsOpen.Should().BeTrue());
            if (loseFocus)
            {
                f.Editor.TextArea.FindLogicalAncestorOfType<Window>()!.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                await f.CompletionWindow.ShouldEventuallySatisfy(x => x.IsOpen.Should().BeFalse());
            }

            await f.Editor.TextArea.Type("g_");
            await f.CompletionWindow.ShouldEventuallySatisfy(x => x.IsOpen.Should().BeTrue());
            return f.CompletionWindow.GetCurrentCompletionListEntries().Select(x => x.Text).ToArray();
        }
    }
}
