using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Marky.Utils;

public class VariableProcessor
{
    private static readonly Regex VariableRegex = new Regex(@"\{\{([a-zA-Z0-9_\.]+)\}\}", RegexOptions.Compiled);
    
    private readonly Dictionary<string, object> _variables;
    private readonly string? _filename;

    public VariableProcessor(Dictionary<string, object> variables, string? filename = null)
    {
        _variables = variables ?? new Dictionary<string, object>();
        _filename = filename;
    }

    /// <summary>
    /// Processes variable substitution in the given text.
    /// Supports {{variable}} and {{object.property}} syntax.
    /// </summary>
    public string Process(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        return VariableRegex.Replace(text, match =>
        {
            var variablePath = match.Groups[1].Value;
            var value = GetVariableValue(variablePath);
            return value ?? match.Value; // Return original if not found
        });
    }

    /// <summary>
    /// Gets a variable value, supporting nested object access with dot notation.
    /// </summary>
    private string? GetVariableValue(string path)
    {
        // Check built-in variables first
        var builtInValue = GetBuiltInVariable(path);
        if (builtInValue != null)
            return builtInValue;

        // Split path for nested access
        var parts = path.Split('.');
        object? current = null;

        // Navigate through the path
        for (int i = 0; i < parts.Length; i++)
        {
            var part = parts[i];

            if (i == 0)
            {
                // First level - look in variables dictionary
                if (!_variables.TryGetValue(part, out current))
                    return null;
            }
            else
            {
                // Nested level - navigate through properties
                if (current == null)
                    return null;

                current = GetNestedValue(current, part);
                if (current == null)
                    return null;
            }
        }

        return current?.ToString();
    }

    /// <summary>
    /// Gets built-in variables like date, filename, etc.
    /// </summary>
    private string? GetBuiltInVariable(string name)
    {
        return name switch
        {
            "date" => DateTime.Now.ToString("yyyy-MM-dd"),
            "datetime" => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            "year" => DateTime.Now.Year.ToString(),
            "month" => DateTime.Now.Month.ToString(),
            "day" => DateTime.Now.Day.ToString(),
            "filename" => _filename != null ? System.IO.Path.GetFileNameWithoutExtension(_filename) : null,
            "filename_ext" => _filename != null ? System.IO.Path.GetFileName(_filename) : null,
            _ => null
        };
    }

    /// <summary>
    /// Gets a nested value from an object (dictionary or object properties).
    /// </summary>
    private object? GetNestedValue(object obj, string key)
    {
        // If it's a dictionary, use dictionary access
        if (obj is Dictionary<string, object> dict)
        {
            return dict.TryGetValue(key, out var value) ? value : null;
        }

        // If it's an IDictionary<object, object> (from YAML deserialization)
        if (obj is System.Collections.IDictionary genericDict)
        {
            if (genericDict.Contains(key))
                return genericDict[key];
        }

        // Try reflection for object properties
        var type = obj.GetType();
        var property = type.GetProperty(key);
        if (property != null)
        {
            return property.GetValue(obj);
        }

        return null;
    }
}

