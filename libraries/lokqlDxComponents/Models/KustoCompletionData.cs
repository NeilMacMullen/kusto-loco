using Avalonia.Media;
using AvaloniaEdit.CodeCompletion;
using AvaloniaEdit.Document;
using AvaloniaEdit.Editing;
using Kusto.Language.Editor;

namespace lokqlDxComponents.Models;

public class KustoCompletionData(CompletionItem item, IImage? image) : ICompletionData
{
    public string Text => item.MatchText;
    public object Content => item.DisplayText;
    public object Description => item.Kind.ToString();
    public IImage? Image => image;
    public double Priority => 1;

    public void Complete(TextArea textArea, ISegment completionSegment, EventArgs insertionRequestEventArgs)
    {
        var before = item.BeforeText;
        if (completionSegment.Offset > 0 &&
            textArea.Document.GetCharAt(completionSegment.Offset - 1) == '|' &&
            !before.StartsWith(' '))
            before = " " + before;
        var text = before + item.AfterText;
        textArea.Document.Replace(completionSegment, text);
        textArea.Caret.Offset = completionSegment.Offset + before.Length;
    }
}
