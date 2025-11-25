using Marky;
using Xunit;

namespace Marky.Tests.RuleTests
{
    public class TableRuleTests
    {
        private readonly MarkdownConverter _converter = new();

        [Fact]
        public void Convert_ShouldParseSimpleTable()
        {
            var markdown = "| Header 1 | Header 2 |\n|---|---|\n| Cell 1 | Cell 2 |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>Header 1</th>\n      <th>Header 2</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td>Cell 1</td>\n      <td>Cell 2</td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldParseTableWithDifferentAlignments()
        {
            var markdown = "| Left | Center | Right |\n|:---|:---:|---:|\n| L | C | R |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th style=\"text-align: left;\">Left</th>\n      <th style=\"text-align: center;\">Center</th>\n      <th style=\"text-align: right;\">Right</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td style=\"text-align: left;\">L</td>\n      <td style=\"text-align: center;\">C</td>\n      <td style=\"text-align: right;\">R</td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldParseTableWithInlineMarkdown()
        {
            var markdown = "| **Bold** | *Italic* |\n|---|---|\n| `Code` | [Link](url) |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th><strong>Bold</strong></th>\n      <th><em>Italic</em></th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td><code>Code</code></td>\n      <td><a href=\"url\">Link</a></td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleTableFollowedByParagraph()
        {
            var markdown = "| H1 | H2 |\n|---|---|\n| C1 | C2 |\n\nNew paragraph.";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>H1</th>\n      <th>H2</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td>C1</td>\n      <td>C2</td>\n  </tr>\n  </tbody>\n</table>\n<p>New paragraph.</p>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleEscapedPipesInTableCells()
        {
            var markdown = "| Syntax | Example |\n|---|---|\n| Escaped pipe | Use \\| for pipe |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>Syntax</th>\n      <th>Example</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td>Escaped pipe</td>\n      <td>Use | for pipe</td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleMultipleEscapedPipesInSingleCell()
        {
            var markdown = "| Command | Description |\n|---|---|\n| grep \\| awk | Pipes together \\| commands |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>Command</th>\n      <th>Description</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td>grep | awk</td>\n      <td>Pipes together | commands</td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleEscapedPipesInHeaderCells()
        {
            var markdown = "| A \\| B | C \\| D |\n|---|---|\n| Cell 1 | Cell 2 |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>A | B</th>\n      <th>C | D</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td>Cell 1</td>\n      <td>Cell 2</td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleEscapedPipesWithInlineMarkdown()
        {
            var markdown = "| Code | Output |\n|---|---|\n| `echo \\| grep` | **result \\| formatted** |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>Code</th>\n      <th>Output</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td><code>echo | grep</code></td>\n      <td><strong>result | formatted</strong></td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleMultiLineCellWithBackslashContinuation()
        {
            var markdown = "| Header 1 | Header 2 |\n|---|---|\n| Short | This is a long cell \\\nthat continues on the next line |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>Header 1</th>\n      <th>Header 2</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td>Short</td>\n      <td>This is a long cell \nthat continues on the next line</td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleMultiLineCellWithMultipleContinuations()
        {
            var markdown = "| Header 1 | Header 2 |\n|---|---|\n| Short | This is a long cell \\\nthat continues \\\nand another line |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>Header 1</th>\n      <th>Header 2</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td>Short</td>\n      <td>This is a long cell \nthat continues \nand another line</td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleMultiLineCellInFirstColumn()
        {
            var markdown = "| Header 1 | Header 2 |\n|---|---|\n| This is \\\na multi-line \\\nfirst cell | Second |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>Header 1</th>\n      <th>Header 2</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td>This is \na multi-line \nfirst cell</td>\n      <td>Second</td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleMultiLineCellsInMultipleRows()
        {
            var markdown = "| Col1 | Col2 |\n|---|---|\n| Short | Long cell \\\ncontinued | \n| Another \\\nlong one | Short2 |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>Col1</th>\n      <th>Col2</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td>Short</td>\n      <td>Long cell \ncontinued</td>\n  </tr>\n  <tr>\n      <td>Another \nlong one</td>\n      <td>Short2</td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleMultiLineCellWithInlineMarkdown()
        {
            var markdown = "| Header 1 | Header 2 |\n|---|---|\n| Normal | This is **bold** \\\nand *italic* text |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>Header 1</th>\n      <th>Header 2</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td>Normal</td>\n      <td>This is <strong>bold</strong> \nand <em>italic</em> text</td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleMultiLineCellWithAlignment()
        {
            var markdown = "| Left | Center | Right |\n|:---|:---:|---:|\n| L | This is centered \\\ntext | R |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th style=\"text-align: left;\">Left</th>\n      <th style=\"text-align: center;\">Center</th>\n      <th style=\"text-align: right;\">Right</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td style=\"text-align: left;\">L</td>\n      <td style=\"text-align: center;\">This is centered \ntext</td>\n      <td style=\"text-align: right;\">R</td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleMultiLineCellWithEscapedPipes()
        {
            var markdown = "| Header 1 | Header 2 |\n|---|---|\n| Normal | Command \\| grep \\\ncontinued line |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>Header 1</th>\n      <th>Header 2</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td>Normal</td>\n      <td>Command | grep \ncontinued line</td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleTableFollowedByParagraphAfterMultiLineCell()
        {
            var markdown = "| H1 | H2 |\n|---|---|\n| C1 | Multi \\\nline cell |\n\nNew paragraph.";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>H1</th>\n      <th>H2</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td>C1</td>\n      <td>Multi \nline cell</td>\n  </tr>\n  </tbody>\n</table>\n<p>New paragraph.</p>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldNotTreatEscapedBackslashAsContinuation()
        {
            var markdown = "| Header 1 | Header 2 |\n|---|---|\n| Normal | Text ending with \\\\ |\n| Next | Row |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>Header 1</th>\n      <th>Header 2</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td>Normal</td>\n      <td>Text ending with \\</td>\n  </tr>\n  <tr>\n      <td>Next</td>\n      <td>Row</td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleRowspanWithDoubleCaret()
        {
            var markdown = "| Header 1 | Header 2 |\n|---|---|\n| Cell spans two rows ^^ | Cell 1 |\n| | Cell 2 |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>Header 1</th>\n      <th>Header 2</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td rowspan=\"2\">Cell spans two rows</td>\n      <td>Cell 1</td>\n  </tr>\n  <tr>\n      <td>Cell 2</td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleColspanWithGreaterThan()
        {
            var markdown = "| Header 1 | Header 2 | Header 3 |\n|---|---|---|\n| Cell spans cols > | Cell 2 |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>Header 1</th>\n      <th>Header 2</th>\n      <th>Header 3</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td colspan=\"2\">Cell spans cols</td>\n      <td>Cell 2</td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleCombinedRowspanAndColspan()
        {
            var markdown = "| Header 1 | Header 2 | Header 3 |\n|---|---|---|\n| Cell spans rows ^^ and cols > | Cell 2 |\n| | Cell 3 |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>Header 1</th>\n      <th>Header 2</th>\n      <th>Header 3</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td rowspan=\"2\" colspan=\"2\">Cell spans rows and cols</td>\n      <td>Cell 2</td>\n  </tr>\n  <tr>\n      <td>Cell 3</td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleComplexSpanningScenario()
        {
            var markdown = "| Header 1 | Header 2 | Header 3 | Header 4 |\n|---|---|---|---|\n| Rowspan cell ^^ | Colspan cell > | Normal cell |\n| | | Another cell |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>Header 1</th>\n      <th>Header 2</th>\n      <th>Header 3</th>\n      <th>Header 4</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td rowspan=\"2\">Rowspan cell</td>\n      <td colspan=\"2\">Colspan cell</td>\n      <td>Normal cell</td>\n  </tr>\n  <tr>\n      <td>Another cell</td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleMultipleRowspanCells()
        {
            var markdown = "| Col1 | Col2 | Col3 |\n|---|---|---|\n| Span1 ^^ | Span2 ^^ | Normal |\n| | | Normal2 |\n| | | Normal3 |";
            var expected = "<table>\n  <thead>\n    <tr>\n      <th>Col1</th>\n      <th>Col2</th>\n      <th>Col3</th>\n    </tr>\n  </thead>\n  <tbody>\n  <tr>\n      <td rowspan=\"2\">Span1</td>\n      <td rowspan=\"2\">Span2</td>\n      <td>Normal</td>\n  </tr>\n  <tr>\n      <td>Normal2</td>\n  </tr>\n  <tr>\n      <td>Normal3</td>\n  </tr>\n  </tbody>\n</table>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }
    }
}
