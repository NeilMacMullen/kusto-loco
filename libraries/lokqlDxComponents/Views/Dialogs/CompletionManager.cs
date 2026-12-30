using System.Diagnostics.CodeAnalysis;
using Avalonia.Input;
using Avalonia.Threading;
using AvaloniaEdit;
using Intellisense;
using Kusto.Language.Editor;
using lokqlDxComponents.Models;
using lokqlDxComponents.Services;
using lokqlDxComponents.ViewModels;

namespace lokqlDxComponents.Views.Dialogs;

public class CompletionManager : IDisposable
{
    private readonly TextEditor _textEditor;
    private readonly IEditorCursorViewModel _editorHelper;
    private readonly ICompletionManagerServiceLocator _vm;
    private readonly CompletionWindowWrapper _completionWindow;
    private bool _disposed;

    public CompletionManager(TextEditor editor,
        IEditorCursorViewModel editorHelper,
        ICompletionManagerServiceLocator vm,
        CompletionWindowWrapper completionWindow
        )
    {
        _textEditor = editor;
        _editorHelper = editorHelper;
        _vm = vm;
        _textEditor.TextArea.Caret.PositionChanged += Caret_PositionChanged;
        _completionWindow = completionWindow;
    }

    [SuppressMessage("Usage", "VSTHRD100:Avoid async void methods")]
    // ReSharper disable once AsyncVoidMethod
    private async void Caret_PositionChanged(object? sender, EventArgs eventArgs) => await _vm._intellisenseClient.OnCaretPositionChanged();

    private ShowCompletionOptions CreateShowCompletionOptions(CompletionRequest completionRequest) => new()
    {
        Completions = completionRequest
            .Completions.OrderBy(x => x.Name)
            .Select(entry =>
                new QueryEditorCompletionData(entry, completionRequest.Prefix, completionRequest.Rewind)
                {
                    Image = _vm._intellisenseClient._imageProvider.GetImage(entry.Hint)
                }
            )
            .ToList(),
        OnCompletionWindowDataPopulated = completionRequest.OnCompletionWindowDataPopulated
    };

    private void ShowCompletions(CompletionRequest request) => ShowCompletions(CreateShowCompletionOptions(request));
    private void ShowCompletions(ShowCompletionOptions options) => _completionWindow.ShowCompletions(options);

    private async Task<bool> ShowPathCompletions()
    {
        // Avoid unnecessary IO calls
        if (_completionWindow.IsOpen) return false;

        var currentLineText = _editorHelper.GetCurrentLineText();
        var offset = _textEditor.CaretOffset;
        var version = _textEditor.Document.Version;

        var result = await _vm._intellisenseClient.GetPathCompletions(currentLineText);
        if (_textEditor.CaretOffset != offset || _textEditor.Document.Version != version)
            return false;
        if (result.IsEmpty()) return false;

        var opts = new CompletionRequest
        {
            Completions = result.Entries,
            Rewind = 0,
            OnCompletionWindowDataPopulated = completionWindow =>
            {
                // https://github.com/AvaloniaUI/AvaloniaEdit/blob/c8b0d481ec65eaebec2167165e79f62c363462b7/src/AvaloniaEdit/CodeCompletion/CompletionWindow.cs#L224-L257
                // https://github.com/AvaloniaUI/AvaloniaEdit/blob/c8b0d481ec65eaebec2167165e79f62c363462b7/src/AvaloniaEdit/CodeCompletion/CompletionList.cs#L336
                // Avalon(ia)Edit's CompletionWindow behavior is mostly independent of our code once the completion window is open.
                // Its internal filtering and selection algorithm is not a simple Contains or StartsWith. It calculates a quality score based on a prioritized list of string comparison strategies.
                // It is also transitively dependent on 2 variables with different lifecycles:
                // 1. The starting offset of the texteditor's caret when the CompletionWindow was first opened
                // 2. Its current offset of the texteditor's caret as the user types
                // Therefore, we need to be cognizant when implementing features related to the caret position.


                // This ensures consistent completion behavior when we lose focus and resume typing for paths.
                // Since path completion is unique in that path completion can start from a letter (e.g. "/myFol" => "/myFold"), we need to ensure that not only does the insertion "rewind" consistently,
                // the filtering algorithm also produces consistent results as we traverse through the lifecycles of both the starting offset and the current offset.
                // Typing "/myFold" should produce the same list of available results as typing "/myFol" (focus loss) + "d".
                // For every key stroke in "/myFolder", its result should be the same as doing the same, but pressing "ESC" before the next keystroke.
                // Since we already adjusted the cursor's starting offset, we do not need to add any additional "rewinding" in the ICompletionData we pass to the completion window.
                completionWindow.StartOffset = _textEditor.CaretOffset - result.Filter.Length;


                // when editor loses focus mid-path and user resumes typing, it won't require a second keypress to select the relevant result
                completionWindow.CompletionList.SelectItem(result.Filter);
                if (!completionWindow.CompletionList.CurrentList.Any())
                    completionWindow.Close();
            }
        };

        ShowCompletions(opts);


        return true;


    }

    public async Task HandleKeyDown(TextInputEventArgs e)
    {
        var originalOffset = _textEditor.CaretOffset;
        var originalVersion = _textEditor.Document.Version;
        // don't return early here if it successfully closes, will break nested dir autocompletion i.e. /abc/d/...
        _completionWindow.CloseIfEmpty();

        if (await ShowPathCompletions())
            return;

        if (_textEditor.CaretOffset != originalOffset || _textEditor.Document.Version != originalVersion)
            return;

        var line = _editorHelper.GetCurrentLineText().TrimStart();
        var isCommand = line.StartsWith('.') || line.StartsWith('#');
        var leftOfCaret = _editorHelper.TextToLeftOfCaret();
        if (e.Text == "$" && leftOfCaret.EndsWith("$$"))
        {
            _completionWindow.Close();
            return;
        }
        var options = e.Text switch
        {
            // only show completions if we are at the start of a line
            "." when leftOfCaret.TrimStart() is "." => new()
            {
                Completions = _vm.InternalCommands
            },
            "@" when !isCommand => new()
            {
                Completions = _vm.GetColumns(_editorHelper.GetTextAroundCursor()),
                Rewind = 1
            },
            "[" when !isCommand => new()
            {
                Completions = _vm.GetTables(_editorHelper.GetTextAroundCursor()),
                Rewind = 1
            },
            "$" => new()
            {
                Completions = _vm.SettingNames
            },
            "(" when leftOfCaret.EndsWith("$(") && !leftOfCaret.EndsWith("$$(") => new()
            {
                Completions = _vm.SettingNames
            },
            "?" when !isCommand => new()
            {
                Completions = _vm.KqlFunctionEntries,
                Rewind = 1
            },
            _ => CompletionRequest.Empty
        };

        if (options.Completions.Count > 0)
        {
            _completionWindow.Close();
            ShowCompletions(options);
            return;
        }

        if (e.Text == "$" || (e.Text == "(" && leftOfCaret.EndsWith("$(")))
        {
            _completionWindow.Close();
            return;
        }

        if (!_completionWindow.IsOpen && e.Text is { Length: 1 })
            ShowKustoCompletions(e.Text[0]);
    }

    private void RetriggerKustoCompletions()
    {
        var document = _textEditor.Document;
        var version = document.Version;
        var caret = _textEditor.CaretOffset;
        // Wait until the accepting key and the previous completion window have finished processing.
        Dispatcher.UIThread.Post(() =>
        {
            if (!_disposed && _textEditor.Document == document && document.Version == version &&
                _textEditor.CaretOffset == caret && !_completionWindow.IsOpen)
                ShowKustoCompletions(' ', force: true);
        });
    }

    private void ShowKustoCompletions(char key, bool force = false)
    {
        var document = _textEditor.Document;
        var caret = _textEditor.CaretOffset;
        var current = document.GetLineByOffset(caret);
        var currentText = document.GetText(current.Offset, current.Length);
        if (currentText.TrimStart().StartsWith('.') || currentText.TrimStart().StartsWith('#'))
            return;

        var leftOfCaret = document.GetText(current.Offset, caret - current.Offset);
        if (System.Text.RegularExpressions.Regex.IsMatch(leftOfCaret, @"\$\(?[a-zA-Z0-9_.]*$"))
            return;

        var first = current;
        while (first.PreviousLine is { } previous && IsQueryLine(previous))
            first = previous;
        var last = current;
        while (last.NextLine is { } next && IsQueryLine(next))
            last = next;

        var left = document.GetText(first.Offset, caret - first.Offset);
        var right = document.GetText(caret, last.EndOffset - caret);
        var interpolatedLeft = _vm.InterpolateCompletionText(left);
        var interpolatedRight = _vm.InterpolateCompletionText(right);
        // Only the final query block of the pre-query text shares scope with this block.
        var contextLines = new List<string>();
        foreach (var line in _vm.CompletionContext.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('.') || trimmed.StartsWith('#'))
                contextLines.Clear();
            else
                contextLines.Add(line);
        }
        var context = contextLines.Count == 0
            ? ""
            : _vm.InterpolateCompletionText(string.Join("\n", contextLines)) + "\n";
        var position = context.Length + interpolatedLeft.Length;
        var precedingText = _vm.CompletionContext + "\n" + document.GetText(0, first.Offset);
        var service = new KustoCodeService(_vm.GetCompletionCode(
            context + interpolatedLeft + interpolatedRight, precedingText));
        CompletionInfo result;
        if (force || service.ShouldAutoComplete(position, key))
            result = service.GetCompletionItems(position);
        else
        {
            if (!char.IsLetterOrDigit(key) && key != '_')
                return;
            result = service.GetCompletionItems(position);
            var editEnd = result.EditStart + result.EditLength;
            if (editEnd <= position || !service.ShouldAutoComplete(editEnd, key))
                return;
        }
        var startInLeft = result.EditStart - context.Length;
        var originalStart = startInLeft - (interpolatedLeft.Length - left.Length);
        if (originalStart < 0 || originalStart > left.Length ||
            _vm.InterpolateCompletionText(left[..originalStart]).Length != startInLeft)
            return;
        var endInRight = result.EditStart + result.EditLength - position;
        if (endInRight < 0)
            return;
        var originalEnd = 0;
        if (endInRight > 0)
        {
            while (originalEnd < right.Length &&
                   _vm.InterpolateCompletionText(right[..originalEnd]).Length < endInRight)
                originalEnd++;
            if (_vm.InterpolateCompletionText(right[..originalEnd]).Length != endInRight)
                return;
        }

        var items = result.Items.Select(item => new KustoCompletionData(item,
            _vm._intellisenseClient._imageProvider.GetImage(item.Kind switch
            {
                CompletionKind.Table => IntellisenseHint.Table,
                CompletionKind.Column => IntellisenseHint.Column,
                CompletionKind.BuiltInFunction or CompletionKind.AggregateFunction or
                    CompletionKind.LocalFunction or CompletionKind.DatabaseFunction => IntellisenseHint.Function,
                _ => IntellisenseHint.None
            }), RetriggerKustoCompletions)).ToArray();
        _completionWindow.ShowCompletions(new ShowCompletionOptions
        {
            Completions = items,
            OnCompletionWindowDataPopulated = window =>
            {
                window.StartOffset = first.Offset + originalStart;
                window.EndOffset = caret + originalEnd;
                window.CompletionList.SelectItem(document.GetText(window.StartOffset, caret - window.StartOffset));
            }
        });
        return;

        bool IsQueryLine(AvaloniaEdit.Document.DocumentLine line)
        {
            var text = document.GetText(line.Offset, line.Length).Trim();
            return text.Length > 0 && !text.StartsWith('.') && !text.StartsWith('#');
        }
    }

    public void Dispose()
    {
        _disposed = true;
        _textEditor.TextArea.Caret.PositionChanged -= Caret_PositionChanged;
        _completionWindow.Close();
    }
}