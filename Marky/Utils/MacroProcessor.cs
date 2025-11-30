using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Marky.Utils;

/// <summary>
/// Processes parameterized macros defined in metadata.
/// Supports syntax: {{macroName: content}} where content replaces {0} in macro template.
/// </summary>
public class MacroProcessor
{
    // Matches {{macroName: content}} where content can contain most characters
    // Uses non-greedy matching with negative lookahead to handle content with single }
    private static readonly Regex MacroRegex = new Regex(@"\{\{([a-zA-Z0-9_]+):\s*((?:[^}]|}(?!}))*?)\}\}", RegexOptions.Compiled);
    
    private readonly Dictionary<string, string> _macros;
    private readonly Dictionary<string, string> _builtInMacros;

    public MacroProcessor(Dictionary<string, object> metadata, string? filename = null)
    {
        _macros = ExtractMacrosFromMetadata(metadata);
        _builtInMacros = InitializeBuiltInMacros(filename);
    }

    /// <summary>
    /// Processes macro expansion in the given text.
    /// Supports {{macroName: content}} syntax.
    /// </summary>
    public string Process(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        // Process macros iteratively to handle nested macros
        string result = text;
        string previousResult;
        int maxIterations = 10; // Prevent infinite loops
        int iterations = 0;

        do
        {
            previousResult = result;
            result = MacroRegex.Replace(result, match =>
            {
                var macroName = match.Groups[1].Value;
                var content = match.Groups[2].Value.Trim();

                return ExpandMacro(macroName, content) ?? match.Value;
            });
            iterations++;
        } while (result != previousResult && iterations < maxIterations);

        return result;
    }

    /// <summary>
    /// Expands a macro with the given content.
    /// </summary>
    private string? ExpandMacro(string macroName, string content)
    {
        // Check built-in macros first
        if (_builtInMacros.TryGetValue(macroName, out var builtInTemplate))
        {
            return ReplaceParameters(builtInTemplate, new[] { content });
        }

        // Check user-defined macros
        if (_macros.TryGetValue(macroName, out var template))
        {
            return ReplaceParameters(template, new[] { content });
        }

        return null;
    }

    /// <summary>
    /// Replaces parameter placeholders ({0}, {1}, etc.) with provided values.
    /// </summary>
    private string ReplaceParameters(string template, string[] parameters)
    {
        if (string.IsNullOrEmpty(template))
            return template;

        var result = template;
        for (int i = 0; i < parameters.Length; i++)
        {
            var placeholder = $"{{{i}}}";
            result = result.Replace(placeholder, parameters[i]);
        }

        // Replace any remaining placeholders with empty string to avoid leaving {0} in output
        result = Regex.Replace(result, @"\{(\d+)\}", string.Empty);

        return result;
    }

    /// <summary>
    /// Extracts macro definitions from metadata.
    /// Looks for a "macros" key in the metadata dictionary.
    /// </summary>
    private Dictionary<string, string> ExtractMacrosFromMetadata(Dictionary<string, object> metadata)
    {
        var macros = new Dictionary<string, string>();

        if (metadata == null || !metadata.TryGetValue("macros", out var macrosObj))
            return macros;

        // Handle different possible structures
        if (macrosObj is Dictionary<string, object> macrosDict)
        {
            foreach (var kvp in macrosDict)
            {
                if (kvp.Value is string template)
                {
                    macros[kvp.Key] = template;
                }
            }
        }
        else if (macrosObj is System.Collections.IDictionary genericDict)
        {
            foreach (System.Collections.DictionaryEntry entry in genericDict)
            {
                if (entry.Key is string key && entry.Value is string template)
                {
                    macros[key] = template;
                }
            }
        }

        return macros;
    }

    /// <summary>
    /// Initializes built-in macros (date, author, version) that can accept parameters.
    /// </summary>
    private Dictionary<string, string> InitializeBuiltInMacros(string? filename)
    {
        var builtIns = new Dictionary<string, string>();

        // Built-in macros that can format dates
        builtIns["date"] = "{0}"; // Simple pass-through, can be enhanced
        builtIns["author"] = "{0}";
        builtIns["version"] = "{0}";

        return builtIns;
    }
}

