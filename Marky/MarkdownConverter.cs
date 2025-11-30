using System.Text;
using System.Text.RegularExpressions;
using Marky.Rules;
using Marky.States;
using Marky.Utils;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Marky;

public class Header
{
    public int Level { get; set; }
    public required string Text { get; set; }
    public required string Id { get; set; }
}

/// <summary>
/// Orchestrates the conversion of a full Markdown document to HTML.
/// This converter is stateful and processes a document line by line.
/// </summary>
public class MarkdownConverter
{
    private readonly List<IParseRule> _blockRules;
    private readonly List<IParseRule> _inlineRules;
    private readonly Dictionary<BlockState, IState> _states;
    private string[] _lines = Array.Empty<string>();
    private int _currentLineIndex;

    private readonly Stack<(ListType Type, int Indentation)> _listStateStack = new();
    private readonly List<string> _paragraphBuffer = new();
    private IState _currentState;
    private readonly IContentLoader _contentLoader;

    internal string PotentialTableHeader { get; set; } = string.Empty;

    internal string? CodeBlockLanguage { get; set; }
    internal ISet<int>? CodeBlockHighlightedLines { get; set; }
    internal int CodeBlockLineNumber { get; set; }

    public bool HasMath { get; internal set; }
    public bool HasTabbedCodeBlocks { get; internal set; }

    internal Dictionary<string, string> Footnotes { get; } = new();
    internal Dictionary<string, string> Abbreviations { get; } = new();
    internal Dictionary<string, string> MathRegistry { get; } = new();
    internal Dictionary<string, string> Citations { get; } = new();
    internal HashSet<string> UsedCitations { get; } = new();

    public List<Header> Headers { get; } = new();
    public Dictionary<string, object> Metadata { get; private set; } = new();
    
    /// <summary>
    /// Optional metadata validator. If set, metadata will be validated against the schema.
    /// </summary>
    public MetadataValidator? MetadataValidator { get; set; }
    
    /// <summary>
    /// If true, validation errors will throw exceptions. If false, errors are collected but conversion continues.
    /// </summary>
    public bool ThrowOnValidationError { get; set; } = false;
    
    /// <summary>
    /// Contains validation errors from the last conversion, if any.
    /// </summary>
    public MetadataValidationResult? LastValidationResult { get; private set; }

    /// <summary>
    /// When true, single newlines inside a paragraph are rendered as <br/>.
    /// When false, single newlines are treated as regular spaces (paragraph flow).
    /// Two trailing spaces at the end of a line always produce a <br/>.
    /// </summary>
    public bool PreserveLineBreaks { get; set; } = false;

    /// <summary>
    /// When true, automatically generates slug IDs for headers and adds anchor links.
    /// When false, headers will not have auto-generated IDs.
    /// Defaults to false for backward compatibility.
    /// </summary>
    public bool AutoGenerateHeaderIds { get; set; } = false;

    /// <summary>
    /// When true, adds copy-to-clipboard buttons next to header anchor links.
    /// Requires headers to have IDs (either auto-generated or manually specified).
    /// Defaults to false for backward compatibility.
    /// </summary>
    public bool EnableAnchorLinkCopy { get; set; } = false;

    /// <summary>
    /// Tracks used header IDs to prevent duplicates by adding numeric suffixes.
    /// </summary>
    internal HashSet<string> UsedHeaderIds { get; } = new();
    
    public bool EnableReadingTime { get; set; } = true;
    public int WordsPerMinute { get; set; } = 200;

    /// <summary>
    /// When true, automatically generates hierarchical numbering for headings (e.g., 1, 1.1, 1.1.1).
    /// </summary>
    public bool NumberHeadings { get; set; } = false;

    /// <summary>
    /// The heading level to start numbering from (1-6). Default is 1.
    /// </summary>
    public int NumberHeadingsStartLevel { get; set; } = 1;

    /// <summary>
    /// Maximum depth of numbering (e.g., 3 means up to x.x.x). Default is 6.
    /// </summary>
    public int NumberHeadingsDepth { get; set; } = 6;

    /// <summary>
    /// Format string for heading numbers. Use {0} for the number. Default is "{0}. ".
    /// </summary>
    public string? NumberHeadingsFormat { get; set; }

    /// <summary>
    /// The heading numberer instance, created when NumberHeadings is enabled.
    /// </summary>
    internal HeadingNumberer? HeadingNumberer { get; private set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="MarkdownConverter"/> class,
    /// pre-populating the rule sets and states.
    /// </summary>
    public MarkdownConverter(IContentLoader? contentLoader = null)
    {
        _contentLoader = contentLoader ?? new FileSystemContentLoader();

        _blockRules = new List<IParseRule> {
        new HorizontalRule(),
        new HeaderRule(this),
        new FencedCodeBlockRule(),
        new TableRule(),
        new TaskListRule(),
        new AdmonitionRule(),
        new FootnoteDefinitionRule(this),
        new AbbreviationDefinitionRule(this),
        new CitationDefinitionRule(this)
    };

        _inlineRules = new List<IParseRule>
    {
        new MathRule(this),
        // EscapeRule removed from here to prevent early unescaping. It is applied explicitly at the end.
        new AbbreviationRule(this),
        new CitationRule(this),
        new EmojiRule(),
        new VideoRule(), // Process videos before images to intercept video syntax
        new ImageRule(),
        new LinkRule(),
        new SpoilerRule(),
        new KeyboardRule(),
        new SubscriptSuperscriptRule(),
        new BoldItalicRule(),
        new BoldRule(),
        new ItalicRule(),
        new HighlightRule(),
        new StrikethroughRule(),
        new FootnoteReferenceRule(),
        new AutoLinkRule(),
        new ProgressBarRule(),
    };

        _states = new Dictionary<BlockState, IState>
    {
        { BlockState.None, new NoneState() },
        { BlockState.InList, new InListState() },
        { BlockState.InBlockquote, new InBlockquoteState() },
        { BlockState.InFencedCodeBlock, new InFencedCodeBlockState() },
        { BlockState.InTable, new InTableState() },
        { BlockState.InAdmonition, new InAdmonitionState() },
        { BlockState.InCollapsibleSection, new InCollapsibleSectionState() },
        { BlockState.InTabbedCodeBlock, new InTabbedCodeBlockState() }
    };
        _currentState = _states[BlockState.None];
    }
    /// <summary>
    /// Gets the number prefix for a heading at the specified level.
    /// Returns null if heading numbering is disabled or level is below start level.
    /// </summary>
    /// <param name="level">The heading level (1-6).</param>
    /// <returns>The formatted number prefix, or null.</returns>
    public string? GetHeadingNumber(int level)
    {
        return HeadingNumberer?.GetNumber(level);
    }

    public void ConfigureImageRule(bool copyAssets, string inputDirectory, string outputDirectory)
    {
        var imageRule = _inlineRules.OfType<ImageRule>().FirstOrDefault();
        if (imageRule != null)
        {
            imageRule.Configure(copyAssets, inputDirectory, outputDirectory);
        }
    }

    public void ConfigureVideoRule(bool copyAssets, string inputDirectory, string outputDirectory)
    {
        var videoRule = _inlineRules.OfType<VideoRule>().FirstOrDefault();
        if (videoRule != null)
        {
            videoRule.Configure(copyAssets, inputDirectory, outputDirectory);
        }
    }

    public void ConfigureLinkRule(bool rewriteMdLinks, bool openExternalLinksInNewTab = true)
    {
        var linkRule = _inlineRules.OfType<LinkRule>().FirstOrDefault();
        if (linkRule != null)
        {
            linkRule.Configure(rewriteMdLinks, openExternalLinksInNewTab);
        }
    }

    internal string? PeekNextLine()
    {
        if (_lines is not null && _currentLineIndex + 1 < _lines.Length)
        {
            return _lines[_currentLineIndex + 1];
        }
        return null;
    }

    internal void AdvanceLine()
    {
        _currentLineIndex++;
    }

    private string GenerateTocHtml()
    {
        var tocBuilder = new StringBuilder();
        tocBuilder.Append("<ul>\n");

        foreach (var header in Headers)
        {
            tocBuilder.Append($"<li><a href=\"#{header.Id}\">{header.Text}</a></li>\n");
        }

        tocBuilder.Append("</ul>");
        return tocBuilder.ToString();
    }

    /// <summary>
    /// Converts a multi-line string of Markdown into a complete HTML document body.
    /// </summary>
    /// <param name="markdownText">The complete Markdown text.</param>
    /// <param name="generateToc">Whether to generate a table of contents.</param>
    /// <param name="basePath">The path to the file being converted, for resolving includes.</param>
    /// <returns>The converted HTML body content.</returns>
    public string Convert(string markdownText, bool generateToc = false, string? basePath = null)
    {
        if (basePath != null)
        {
            var includeProcessor = new IncludeProcessor(_contentLoader);
            markdownText = includeProcessor.Process(markdownText, basePath);
        }

        Metadata.Clear();
        HasMath = false;
        MathRegistry.Clear();
        var lines = markdownText.Split('\n').Select(l => l.TrimEnd()).ToList();

        if (lines.Count > 1 && lines[0].Trim() == "---")
        {
            var frontMatterLines = new List<string>();
            var i = 1;
            while (i < lines.Count && lines[i].Trim() != "---")
            {
                frontMatterLines.Add(lines[i]);
                i++;
            }

            if (i < lines.Count && lines[i].Trim() == "---")
            {
                var yaml = string.Join("\n", frontMatterLines);
                var deserializer = new DeserializerBuilder()
                    .WithNamingConvention(CamelCaseNamingConvention.Instance)
                    .Build();

                try
                {
                    Metadata = deserializer.Deserialize<Dictionary<string, object>>(yaml) ?? new Dictionary<string, object>();
                    
                    // Validate metadata if validator is set
                    if (MetadataValidator != null)
                    {
                        LastValidationResult = MetadataValidator.Validate(Metadata);
                        if (!LastValidationResult.IsValid)
                        {
                            var errorMessages = string.Join("\n", LastValidationResult.Errors.Select(e => $"  - {e.Field}: {e.Message}"));
                            var errorText = $"Metadata validation failed:\n{errorMessages}";
                            
                            if (ThrowOnValidationError)
                            {
                                throw new InvalidOperationException(errorText);
                            }
                            else
                            {
                                // Log validation errors but continue processing
                                // Errors are available via LastValidationResult property
                            }
                        }
                    }
                    
                    lines = lines.Skip(i + 1).ToList();
                }
                catch (Exception)
                {
                    // Ignore if YAML is invalid (backward compatibility)
                }
            }
        }

        // Process variable substitution after front matter parsing
        // Always process to support built-in variables even without custom metadata
        var variableProcessor = new VariableProcessor(Metadata, basePath);
        lines = lines.Select(line => variableProcessor.Process(line)).ToList();

        // Process macros after variable substitution (so macro definitions can use variables)
        var macroProcessor = new MacroProcessor(Metadata, basePath);
        lines = lines.Select(line => macroProcessor.Process(line)).ToList();

        // Reading time integration
        if (EnableReadingTime)
        {
            var contentToCount = string.Join("\n", lines);
            var wordCount = WordCounter.CountWords(contentToCount);
            var reading = ReadingTimeEstimator.Estimate(wordCount, WordsPerMinute);

            // Add to metadata so templates and HtmlBuilder can access it.
            Metadata["word_count"] = reading.WordCount;
            Metadata["reading_time_minutes"] = reading.Minutes;
            Metadata["reading_time_text"] = reading.Text;
        }
        
        lines = AttributeListPreprocessor.ProcessLines(lines);
        var htmlBody = new List<string>();
        var initialLines = lines;
        var processedLines = new List<string?>(initialLines);

        processedLines = DefinitionListRule.ProcessDefinitionLists(processedLines);

        _listStateStack.Clear();
        _paragraphBuffer.Clear();
        _currentState = _states[BlockState.None];
        CodeBlockLanguage = string.Empty;
        Footnotes.Clear();
        Abbreviations.Clear();
        Citations.Clear();
        UsedCitations.Clear();
        Headers.Clear();
        UsedHeaderIds.Clear();
        HasTabbedCodeBlocks = false;

        // Initialize heading numberer if enabled
        if (NumberHeadings)
        {
            HeadingNumberer = new HeadingNumberer(
                NumberHeadingsStartLevel,
                NumberHeadingsDepth,
                NumberHeadingsFormat
            );
        }
        else
        {
            HeadingNumberer = null;
        }

        // First pass: Identify and process definitions, replacing them with empty strings
        for (int i = 0; i < initialLines.Count; i++)
        {
            var line = initialLines[i];
            foreach (var rule in _blockRules)
            {
                // Only apply definition rules in the first pass
                if (rule is FootnoteDefinitionRule || rule is AbbreviationDefinitionRule || rule is CitationDefinitionRule)
                {
                    var result = rule.Apply(line);
                    if (result == string.Empty) // If the rule consumed the line (it was a definition)
                    {
                        processedLines[i] = string.Empty; // Replace with empty string
                        break;
                    }
                }
            }
        }

        // Second pass: Process content lines (including preserved blank lines)
        _lines = processedLines.Select(l => l ?? string.Empty).ToArray();
        _currentLineIndex = -1;

        while (++_currentLineIndex < _lines.Length)
        {
            var line = _lines[_currentLineIndex];
            ProcessLine(line, htmlBody);
        }

        _currentState.ExitState(this, htmlBody);
        // Flush any remaining paragraph buffer before appending footnotes and bibliography
        FlushParagraphBuffer(htmlBody);
        AppendFootnotesToHtmlBody(htmlBody);
        AppendBibliographyToHtmlBody(htmlBody);

        var finalHtml = string.Join("\n", htmlBody).Trim();

        if (generateToc)
        {
            var tocHtml = GenerateTocHtml();
            finalHtml = finalHtml.Replace("[TOC]", tocHtml);
        }

        if (HasMath)
        {
            Metadata["hasMath"] = true;
        }

        if (HasTabbedCodeBlocks)
        {
            Metadata["hasTabbedCodeBlocks"] = true;
        }

        return finalHtml;
    }

    /// <summary>
    /// Processes a single line of Markdown, managing state and applying rules.
    /// </summary>
    internal void ProcessLine(string line, List<string> htmlBody)
    {
        _currentState.ProcessLine(this, line, htmlBody);
    }

    internal void TransitionToState(BlockState newState, string line, List<string> htmlBody)
    {
        _currentState.ExitState(this, htmlBody);
        _currentState = _states[newState];
        _currentState.EnterState(this, line, htmlBody);
    }

    internal int GetCurrentListIndentation()
    {
        return _listStateStack.Any() ? _listStateStack.Peek().Indentation : -1;
    }

    internal BlockState GetStateForLine(string line)
    {
        // Check for tabbed code block before regular fenced code block
        if (TabbedCodeBlockRule.IsTabbedCodeBlock(line)) return BlockState.InTabbedCodeBlock;
        if (FencedCodeBlockRule.IsFencedCodeBlock(line)) return BlockState.InFencedCodeBlock;
        if (BlockquoteRule.IsBlockquote(line)) return BlockState.InBlockquote;
        if (UnorderedListRule.IsUnorderedList(line) ||
            OrderedListRule.IsOrderedList(line) ||
            TaskListRule.IsTaskListItem(line)) return BlockState.InList;
        if (AdmonitionRule.IsAdmonitionBlock(line)) return BlockState.InAdmonition;
        if (CollapsibleSectionRule.IsCollapsibleStart(line)) return BlockState.InCollapsibleSection;
        return BlockState.None;
    }
    internal void HandleFencedCodeBlockLogic(string line, List<string> htmlBody)
    {
        if (!htmlBody.Any())
            return;

        var lastIndex = htmlBody.Count - 1;
        var current = htmlBody[lastIndex];

        bool isFirstContent = current.EndsWith(">");

        // Track line number within this fenced code block (1-based)
        CodeBlockLineNumber++;
        var lineNumber = CodeBlockLineNumber;

        bool isDiffLanguage =
            !string.IsNullOrEmpty(CodeBlockLanguage) &&
            (CodeBlockLanguage.Equals("diff", StringComparison.OrdinalIgnoreCase) ||
             CodeBlockLanguage.Equals("patch", StringComparison.OrdinalIgnoreCase));

        if (isDiffLanguage)
        {
            var sb = new StringBuilder(current);

            if (!isFirstContent)
                sb.Append('\n');

            string display = line ?? string.Empty;

            // Only treat '+' / '-' at column 0 as diff markers.
            // Escaped literal prefixes: "\+foo" / "\-foo" should NOT be treated as diff.
            bool isEscapedLiteral =
                display.Length >= 2 &&
                display[0] == '\\' &&
                (display[1] == '+' || display[1] == '-');

            bool isAdded = false;
            bool isRemoved = false;

            if (!isEscapedLiteral && display.Length > 0)
            {
                char firstChar = display[0];
                if (firstChar == '+')
                {
                    isAdded = true;
                    display = display.Substring(1);
                }
                else if (firstChar == '-')
                {
                    isRemoved = true;
                    display = display.Substring(1);
                }
            }

            // Escaped literal: "\+foo" -> "+foo", "\-foo" -> "-foo"
            if (isEscapedLiteral)
            {
                display = display.Substring(1);
            }

            // Highlight if this line number is in the parsed {…} set
            bool isHighlighted =
                CodeBlockHighlightedLines != null &&
                CodeBlockHighlightedLines.Contains(lineNumber);

            // Build class string in deterministic order
            var cssClass = "code-line";
            if (isAdded) cssClass += " added";
            if (isRemoved) cssClass += " removed";
            if (isHighlighted) cssClass += " highlighted";

            var encoded = System.Security.SecurityElement.Escape(display);

            sb.Append("<span class=\"")
              .Append(cssClass)
              .Append("\">")
              .Append(encoded)
              .Append("</span>");

            htmlBody[lastIndex] = sb.ToString();
        }
        else
        {
            // original behavior for non-diff languages
            if (isFirstContent)
            {
                htmlBody[lastIndex] += System.Security.SecurityElement.Escape(line);
            }
            else
            {
                htmlBody[lastIndex] += "\n" + System.Security.SecurityElement.Escape(line);
            }
        }
    }


    internal void HandleListLogic(string line, List<string> htmlBody)
    {
        bool isUnordered = UnorderedListRule.IsUnorderedList(line);
        bool isOrdered = OrderedListRule.IsOrderedList(line);
        bool isTaskList = TaskListRule.IsTaskListItem(line);
        bool isOrderedTaskList = TaskListRule.IsOrderedTaskListItem(line);

        ListType type;
        int indentation;

        if (isTaskList || isOrderedTaskList)
        {
            // For ordered task lists, use ordered list structure
            type = isOrderedTaskList ? ListType.Ordered : ListType.Unordered;
            indentation = TaskListRule.GetTaskListIndentation(line);
        }
        else if (isUnordered)
        {
            type = ListType.Unordered;
            indentation = UnorderedListRule.GetIndentation(line);
        }
        else
        {
            type = ListType.Ordered;
            indentation = OrderedListRule.GetIndentation(line);
        }

        // Existing list state management
        while (_listStateStack.Any() && indentation < _listStateStack.Peek().Indentation)
        {
            htmlBody.Add(GetClosingTag(_listStateStack.Pop().Type));
        }

        if (!_listStateStack.Any() || indentation > _listStateStack.Peek().Indentation)
        {
            _listStateStack.Push((type, indentation));
            htmlBody.Add(GetOpeningTag(type));
        }
        else if (indentation == _listStateStack.Peek().Indentation && type != _listStateStack.Peek().Type)
        {
            htmlBody.Add(GetClosingTag(_listStateStack.Pop().Type));
            _listStateStack.Push((type, indentation));
            htmlBody.Add(GetOpeningTag(type));
        }

        // Apply rule and wrap in <li> for ALL task lists (both unordered and ordered)
        string listItemContent;
        if (isTaskList || isOrderedTaskList) // FIXED: Check both types
        {
            var rule = new TaskListRule();
            listItemContent = ApplyInlineRules(rule.Apply(line));
            htmlBody.Add($"<li>{listItemContent}</li>");
        }
        else
        {
            IParseRule rule = isUnordered ? new UnorderedListRule() : new OrderedListRule();
            listItemContent = ApplyInlineRules(rule.Apply(line));
            htmlBody.Add(listItemContent);
        }
    }

    internal void HandleDefaultLogic(string line, List<string> htmlBody)
    {
        if (FencedCodeBlockRule.IsFencedCodeBlock(line)) return;
        if (TabbedCodeBlockRule.IsTabbedCodeBlock(line)) return;

        foreach (var rule in _blockRules)
        {
            var result = rule.Apply(line);
            if (result != line)
            {
                FlushParagraphBuffer(htmlBody);
                htmlBody.Add(ApplyInlineRules(result));
                return;
            }
        }
        _paragraphBuffer.Add(line);
    }

    /// <summary>
    /// Closes all currently open list tags.
    /// </summary>
    internal void CloseAllLists(List<string> htmlBody)
    {
        while (_listStateStack.Any())
        {
            htmlBody.Add(GetClosingTag(_listStateStack.Pop().Type));
        }
    }

    /// <summary>
    /// Processes and clears the paragraph buffer, adding a new paragraph to the HTML body.
    /// </summary>
    internal void FlushParagraphBuffer(List<string> htmlBody)
    {
        if (!_paragraphBuffer.Any())
            return;

        // Detect and strip a trailing attribute list on the last paragraph line
        var attrs = new AttributeList();

        int lastIndex = _paragraphBuffer.Count - 1;
        var lastLineRaw = _paragraphBuffer[lastIndex] ?? string.Empty;

        // Match: any text, then whitespace + { ... } at the end
        var attrMatch = Regex.Match(lastLineRaw, @"^(.*?)(\s*\{.*\}\s*)$");
        if (attrMatch.Success)
        {
            var attrText = attrMatch.Groups[2].Value.Trim();

            try
            {
                attrs = AttributeParser.Parse(attrText);
            }
            catch
            {
                // Per spec: ignore malformed attribute lists silently
                attrs = new AttributeList();
            }

            // Strip the attribute list from the visible text
            _paragraphBuffer[lastIndex] = attrMatch.Groups[1].ToString();
        }

        // Build the paragraph content (existing behavior)
        var sb = new System.Text.StringBuilder();

        for (int i = 0; i < _paragraphBuffer.Count; i++)
        {
            var rawLine = _paragraphBuffer[i] ?? string.Empty;

            if (rawLine.EndsWith("\r"))
                rawLine = rawLine.TrimEnd('\r');

            bool isLastLine = (i == _paragraphBuffer.Count - 1);

            // We check the raw line (before applying inline rules)
            bool hasTwoTrailingSpaces = rawLine.Length >= 2 && rawLine.EndsWith("  ");

            if (hasTwoTrailingSpaces)
            {
                var trimmedRaw = rawLine.Substring(0, rawLine.Length - 2);
                var processed = ApplyInlineRulesToContent(trimmedRaw);
                sb.Append(processed);
                sb.Append("<br>\n");
                continue;
            }

            var processedLine = ApplyInlineRulesToContent(rawLine);
            if (!isLastLine)
            {
                if (PreserveLineBreaks)
                {
                    sb.Append(processedLine);
                    sb.Append("<br>\n");
                }
                else
                {
                    sb.Append(processedLine);
                    sb.Append(" ");
                }
            }
            else
            {
                sb.Append(processedLine);
            }
        }

        // Apply attributes to <p> if we found any
        var attrString = attrs.ToHtmlAttributes();
        var paragraphHtml = string.IsNullOrEmpty(attrString)
            ? $"<p>{sb}</p>"
            : $"<p {attrString}>{sb}</p>";

        htmlBody.Add(paragraphHtml);
        _paragraphBuffer.Clear();
    }



    private string GetOpeningTag(ListType type) => type == ListType.Ordered ? "<ol>" : "<ul>";
    private string GetClosingTag(ListType type) => type == ListType.Ordered ? "</ol>" : "</ul>";

    /// <summary>
    /// Appends the collected footnotes to the HTML body.
    /// </summary>
    private void AppendFootnotesToHtmlBody(List<string> htmlBody)
    {
        if (!Footnotes.Any()) return;

        htmlBody.Add("<section class=\"footnotes\">");
        htmlBody.Add("  <ol>");
        foreach (var entry in Footnotes)
        {
            var id = entry.Key;
            var content = ApplyInlineRulesToContent(entry.Value);
            htmlBody.Add($"    <li id=\"fn:{id}\">");
            htmlBody.Add($"      <p>{content} <a href=\"#fnref:{id}\" class=\"footnote-backref\">&#8617;</a></p>");
            htmlBody.Add("    </li>");
        }
        htmlBody.Add("  </ol>");
        htmlBody.Add("</section>");
    }

    /// <summary>
    /// Appends the collected citations as a bibliography section to the HTML body.
    /// </summary>
    private void AppendBibliographyToHtmlBody(List<string> htmlBody)
    {
        if (!UsedCitations.Any()) return;

        htmlBody.Add("<section class=\"bibliography\">");
        htmlBody.Add("  <h2>Bibliography</h2>");
        htmlBody.Add("  <ul>");
        
        // Sort citations alphabetically by key
        var sortedCitations = UsedCitations.OrderBy(key => key).ToList();
        
        foreach (var key in sortedCitations)
        {
            if (Citations.TryGetValue(key, out var content))
            {
                var formattedContent = ApplyInlineRulesToContent(content);
                htmlBody.Add($"    <li id=\"cite:{key}\">");
                htmlBody.Add($"      <span class=\"citation-key\">[{key}]</span> {formattedContent}");
                htmlBody.Add("    </li>");
            }
        }
        
        htmlBody.Add("  </ul>");
        htmlBody.Add("</section>");
    }

    /// <summary>
    /// Applies inline rules to the content within an HTML tag.
    /// </summary>
    private string ApplyInlineRules(string text)
    {
        return Regex.Replace(text, @">([^<]*)<", m => $">{ApplyInlineRulesToContent(m.Groups[1].Value)}<");
    }

    public string RegisterPlaceholder(string content)
    {
        var key = $"__MATH_PH_{Guid.NewGuid():N}__";
        MathRegistry[key] = content;
        return key;
    }

    /// <summary>
    /// Applies all registered inline rules to a string of content.
    /// </summary>
    public string ApplyInlineRulesToContent(string content)
    {
        var codeBlocks = new List<string>();
        var placeholderIndex = 0;

        // Replace inline code with placeholders
        var contentWithPlaceholders = Regex.Replace(content, "`(.+?)`", match =>
        {
            var codeContent = System.Security.SecurityElement.Escape(match.Groups[1].Value);
            codeBlocks.Add($"<code>{codeContent}</code>");
            return $"__CODE_PLACEHOLDER_{placeholderIndex++}__";
        });

        // Apply other inline rules
        var processedContent = _inlineRules.Aggregate(contentWithPlaceholders, (current, rule) => rule.Apply(current));

        // Unescape FIRST to avoid breaking restored code/math
        var unescapedContent = EscapeRule.Unescape(processedContent);

        // Restore Math placeholders
        unescapedContent = Regex.Replace(unescapedContent, "__MATH_PH_[a-f0-9]{32}__", match =>
        {
            if (MathRegistry.TryGetValue(match.Value, out var mathHtml))
            {
                return mathHtml;
            }
            return match.Value;
        });

        // Restore code blocks
        if (codeBlocks.Count > 0)
        {
            placeholderIndex = 0;
            unescapedContent = Regex.Replace(unescapedContent, "__CODE_PLACEHOLDER_\\d+__", match =>
            {
                var block = codeBlocks[placeholderIndex++];
                return block;
            });
        }

        return unescapedContent;
    }
}