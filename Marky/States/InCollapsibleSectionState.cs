using System.Text;
using Marky.Rules;

namespace Marky.States;

public class InCollapsibleSectionState : IState
{
    private readonly StringBuilder _content = new();
    private string _title = "Details";
    private bool _isFirstLine = true;

    public void EnterState(MarkdownConverter converter, string line, List<string> htmlBody)
    {
        _content.Clear();
        _title = CollapsibleSectionRule.ExtractTitle(line);
        _isFirstLine = true;
    }

    public void ProcessLine(MarkdownConverter converter, string line, List<string> htmlBody)
    {
        if (line.Trim() == "+++")
        {
            converter.TransitionToState(BlockState.None, line, htmlBody);
            return;
        }

        if (_isFirstLine)
        {
            _isFirstLine = false;
        }
        else
        {
            _content.Append('\n');
        }

        _content.Append(line);
    }

    public void ExitState(MarkdownConverter converter, List<string> htmlBody)
    {
        var processedContent = converter.ApplyInlineRulesToContent(_content.ToString());

        var collapsibleHtml = $@"<details class=""collapsible-section"">
<summary>{_title}</summary>
<div class=""collapsible-content"">
{processedContent}
</div>
</details>";

        htmlBody.Add(collapsibleHtml);
    }
}