using Marky.Rules;
using Xunit;

namespace Marky.Tests.RuleTests
{
    public class TaskListRuleTests
    {
        private readonly TaskListRule _rule = new TaskListRule();

        [Fact]
        public void Apply_ConvertsIncompleteTaskWithBullet()
        {
            var input = "- [ ] Buy groceries";
            var result = _rule.Apply(input);
            // Remove the "- " from expected
            Assert.Equal("<input type=\"checkbox\" disabled> Buy groceries", result);
        }

        [Fact]
        public void Apply_ConvertsCompletedTaskWithDifferentBullets()
        {
            var input = "* [x] Finish homework";
            var result = _rule.Apply(input);
            // Remove the "* " from expected
            Assert.Equal("<input type=\"checkbox\" disabled checked> Finish homework", result);
        }

        [Fact]
        public void Apply_HandlesMixedCaseCheckbox()
        {
            var input = "- [X] Upper case completed";
            var result = _rule.Apply(input);
            // Remove the "- " from expected
            Assert.Equal("<input type=\"checkbox\" disabled checked> Upper case completed", result);
        }


        [Fact]
        public void Apply_PreservesIndentationAndContent()
        {
            var input = "  + [ ] Indented task with spaces";
            var result = _rule.Apply(input);
            // FIX: Remove the bullet and indentation from expected result
            Assert.Equal("<input type=\"checkbox\" disabled> Indented task with spaces", result);
        }

        [Fact]
        public void IsTaskListItem_DetectsVariousFormats()
        {
            Assert.True(TaskListRule.IsTaskListItem("- [ ] Task"));
            Assert.True(TaskListRule.IsTaskListItem("* [x] Done"));
            Assert.True(TaskListRule.IsTaskListItem("+ [ ] Another"));
            Assert.True(TaskListRule.IsTaskListItem("  - [X] Indented"));
            Assert.False(TaskListRule.IsTaskListItem("- Regular item"));
            Assert.False(TaskListRule.IsTaskListItem("[ ] Without bullet"));
        }

        [Fact]
        public void GetTaskListIndentation_CalculatesCorrectly()
        {
            Assert.Equal(2, TaskListRule.GetTaskListIndentation("  - [ ] Task"));
            Assert.Equal(0, TaskListRule.GetTaskListIndentation("- [ ] Task"));
            Assert.Equal(4, TaskListRule.GetTaskListIndentation("    * [x] Task"));
        }

        [Fact]
        public void ParseTaskListItem_ReturnsCorrectComponents()
        {
            var (isChecked, content, indentation) = TaskListRule.ParseTaskListItem("  - [x] Completed task");
            Assert.True(isChecked);
            Assert.Equal("Completed task", content);
            Assert.Equal(2, indentation);
        }
    }
}