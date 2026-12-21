using Kusto.Language;

namespace lokqlDxComponents.Services;

public interface ICompletionManagerServiceLocator : IIntellisenseResourceProvider
{
    IntellisenseClientAdapter _intellisenseClient { get; }
    KustoCode GetCompletionCode(string query);
    string CompletionContext { get; }
    string InterpolateCompletionText(string text);
}