using System.Text.RegularExpressions;

namespace Marky.Rules
{
    public class TaskListRule : IParseRule
    {
        private static readonly Regex TaskListItemRegex = new(
      @"^(\s*)([*+-]|\d+\.)\s*\[(.)\]\s+(.*)$",  // Added \d+\. for ordered lists
      RegexOptions.Compiled
  );

        public string Apply(string markdown)
        {
            var match = TaskListItemRegex.Match(markdown);
            if (!match.Success)
                return markdown;

            var checkbox = match.Groups[3].Value.Trim().ToLower();
            var content = match.Groups[4].Value;

            var isChecked = checkbox == "x";
            var checkedAttr = isChecked ? " checked" : "";

            // Remove bullets and indentation - only return checkbox + content
            return $"<input type=\"checkbox\" disabled{checkedAttr}> {content}";
        }

        public static bool IsTaskListItem(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return false;

            return TaskListItemRegex.IsMatch(line.Trim());
        }

        public static bool IsOrderedTaskListItem(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return false;

            var match = TaskListItemRegex.Match(line.Trim());
            return match.Success && char.IsDigit(match.Groups[2].Value[0]); // Check if bullet is a number
        }

        public static (bool isChecked, string content, int indentation) ParseTaskListItem(string line)
        {
            var match = TaskListItemRegex.Match(line);
            if (!match.Success)
                return (false, "", 0);

            var indentation = match.Groups[1].Value.Length;
            var checkbox = match.Groups[3].Value.Trim().ToLower();
            var content = match.Groups[4].Value;
            var isChecked = checkbox == "x";

            return (isChecked, content, indentation);
        }

        public static int GetTaskListIndentation(string line)
        {
            var match = TaskListItemRegex.Match(line);
            return match.Success ? match.Groups[1].Value.Length : 0;
        }
    }
}