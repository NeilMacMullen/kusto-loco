using Avalonia.Media;
using AvaloniaEdit.CodeCompletion;
using AvaloniaEdit.Document;
using AvaloniaEdit.Editing;
using Kusto.Language.Editor;

namespace lokqlDxComponents.Models;

public class KustoCompletionData(CompletionItem item, IImage? image, Action retriggerCompletion) : ICompletionData
{
    public string Text => item.MatchText;
    public object Content => item.DisplayText;
    public object Description => item.Kind.ToString();
    public IImage? Image => image;
    public double Priority => 1;

    public void Complete(TextArea textArea, ISegment completionSegment, EventArgs insertionRequestEventArgs)
    {
        var offset = completionSegment.Offset;
        var before = item.BeforeText;
        if (offset > 0 &&
            textArea.Document.GetCharAt(offset - 1) == '|' &&
            !before.StartsWith(' '))
            before = " " + before;
        var text = before + item.AfterText;
        textArea.Document.Replace(completionSegment, text);
        textArea.Caret.Offset = offset + before.Length;
        if (item.Retrigger)
            retriggerCompletion();
    }
}
