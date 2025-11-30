using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Marky.Utils;

/// <summary>
/// Represents a validation error for metadata.
/// </summary>
public class MetadataValidationError
{
    public string Field { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Represents the result of metadata validation.
/// </summary>
public class MetadataValidationResult
{
    public bool IsValid { get; set; }
    public List<MetadataValidationError> Errors { get; set; } = new();
}

/// <summary>
/// Defines a field schema for metadata validation.
/// </summary>
public class FieldSchema
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = "string"; // string, date, array, number, boolean
    public bool Required { get; set; }
    public string? Pattern { get; set; } // Regex pattern for validation
    public string? MinLength { get; set; }
    public string? MaxLength { get; set; }
    public List<string>? AllowedValues { get; set; } // Enum-like validation
}

/// <summary>
/// Defines a metadata schema for validation.
/// </summary>
public class MetadataSchema
{
    public Dictionary<string, FieldSchema> Fields { get; set; } = new();
}

/// <summary>
/// Validates front matter metadata against a schema.
/// </summary>
public class MetadataValidator
{
    private readonly MetadataSchema _schema;
    private readonly bool _strictMode;

    public MetadataValidator(MetadataSchema schema, bool strictMode = false)
    {
        _schema = schema ?? throw new ArgumentNullException(nameof(schema));
        _strictMode = strictMode;
    }

    /// <summary>
    /// Creates a validator from a YAML schema file.
    /// </summary>
    public static MetadataValidator? FromSchemaFile(string schemaFilePath, bool strictMode = false)
    {
        if (!File.Exists(schemaFilePath))
        {
            return null;
        }

        try
        {
            var yaml = File.ReadAllText(schemaFilePath);
            var deserializer = new DeserializerBuilder()
                .WithNamingConvention(CamelCaseNamingConvention.Instance)
                .Build();

            var schemaDict = deserializer.Deserialize<Dictionary<string, object>>(yaml);
            if (schemaDict == null)
            {
                return null;
            }

            var schema = ParseSchemaFromDictionary(schemaDict);
            return new MetadataValidator(schema, strictMode);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Validates metadata against the schema.
    /// </summary>
    public MetadataValidationResult Validate(Dictionary<string, object> metadata)
    {
        var result = new MetadataValidationResult { IsValid = true, Errors = new List<MetadataValidationError>() };

        if (metadata == null)
        {
            metadata = new Dictionary<string, object>();
        }

        // Check required fields
        foreach (var fieldSchema in _schema.Fields.Values)
        {
            if (fieldSchema.Required && !metadata.ContainsKey(fieldSchema.Name))
            {
                result.IsValid = false;
                result.Errors.Add(new MetadataValidationError
                {
                    Field = fieldSchema.Name,
                    Message = $"Required field '{fieldSchema.Name}' is missing."
                });
            }
        }

        // Validate present fields
        foreach (var kvp in metadata)
        {
            var fieldName = kvp.Key;
            var fieldValue = kvp.Value;

            if (_schema.Fields.TryGetValue(fieldName, out var fieldSchema))
            {
                var fieldError = ValidateField(fieldName, fieldValue, fieldSchema);
                if (fieldError != null)
                {
                    result.IsValid = false;
                    result.Errors.Add(fieldError);
                }
            }
            else if (_strictMode)
            {
                // In strict mode, unknown fields are not allowed
                result.IsValid = false;
                result.Errors.Add(new MetadataValidationError
                {
                    Field = fieldName,
                    Message = $"Unknown field '{fieldName}' is not allowed in strict mode."
                });
            }
        }

        return result;
    }

    private MetadataValidationError? ValidateField(string fieldName, object? value, FieldSchema schema)
    {
        if (value == null)
        {
            if (schema.Required)
            {
                return new MetadataValidationError
                {
                    Field = fieldName,
                    Message = $"Field '{fieldName}' is required but is null."
                };
            }
            return null; // Null is allowed for optional fields
        }

        // Type validation
        var typeError = ValidateType(fieldName, value, schema.Type);
        if (typeError != null)
        {
            return typeError;
        }

        // Convert to string for pattern and length validation
        string? stringValue = null;
        if (value is string str)
        {
            stringValue = str;
        }
        else if (value is IEnumerable<object> array)
        {
            // For arrays, validate each element if needed
            return ValidateArray(fieldName, array, schema);
        }
        else
        {
            stringValue = value.ToString();
        }

        // Pattern validation
        if (!string.IsNullOrEmpty(schema.Pattern) && !string.IsNullOrEmpty(stringValue))
        {
            try
            {
                if (!Regex.IsMatch(stringValue, schema.Pattern))
                {
                    return new MetadataValidationError
                    {
                        Field = fieldName,
                        Message = $"Field '{fieldName}' does not match required pattern '{schema.Pattern}'."
                    };
                }
            }
            catch (ArgumentException)
            {
                // Invalid regex pattern - skip pattern validation
            }
        }

        // Length validation
        if (!string.IsNullOrEmpty(stringValue))
        {
            if (!string.IsNullOrEmpty(schema.MinLength) && int.TryParse(schema.MinLength, out int minLen))
            {
                if (stringValue.Length < minLen)
                {
                    return new MetadataValidationError
                    {
                        Field = fieldName,
                        Message = $"Field '{fieldName}' must be at least {minLen} characters long."
                    };
                }
            }

            if (!string.IsNullOrEmpty(schema.MaxLength) && int.TryParse(schema.MaxLength, out int maxLen))
            {
                if (stringValue.Length > maxLen)
                {
                    return new MetadataValidationError
                    {
                        Field = fieldName,
                        Message = $"Field '{fieldName}' must be at most {maxLen} characters long."
                    };
                }
            }
        }

        // Allowed values validation (enum-like)
        if (schema.AllowedValues != null && schema.AllowedValues.Count > 0 && !string.IsNullOrEmpty(stringValue))
        {
            if (!schema.AllowedValues.Contains(stringValue))
            {
                return new MetadataValidationError
                {
                    Field = fieldName,
                    Message = $"Field '{fieldName}' must be one of: {string.Join(", ", schema.AllowedValues)}."
                };
            }
        }

        return null;
    }

    private MetadataValidationError? ValidateType(string fieldName, object value, string expectedType)
    {
        return expectedType.ToLowerInvariant() switch
        {
            "string" => value is string ? null : new MetadataValidationError
            {
                Field = fieldName,
                Message = $"Field '{fieldName}' must be a string, but got {value.GetType().Name}."
            },
            "date" => ValidateDateType(fieldName, value),
            "array" => value is string ? new MetadataValidationError
            {
                Field = fieldName,
                Message = $"Field '{fieldName}' must be an array, but got {value.GetType().Name}."
            } : (value is IEnumerable<object> || (value is System.Collections.IEnumerable && !(value is string)) ? null : new MetadataValidationError
            {
                Field = fieldName,
                Message = $"Field '{fieldName}' must be an array, but got {value.GetType().Name}."
            }),
            "number" => value is int || value is long || value is double || value is float || value is decimal ? null : new MetadataValidationError
            {
                Field = fieldName,
                Message = $"Field '{fieldName}' must be a number, but got {value.GetType().Name}."
            },
            "boolean" => value is bool ? null : new MetadataValidationError
            {
                Field = fieldName,
                Message = $"Field '{fieldName}' must be a boolean, but got {value.GetType().Name}."
            },
            _ => null // Unknown type - skip type validation
        };
    }

    private MetadataValidationError? ValidateDateType(string fieldName, object value)
    {
        if (value is string strValue)
        {
            // Try common date formats
            if (DateTime.TryParse(strValue, out _) || 
                DateTime.TryParseExact(strValue, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out _) ||
                DateTime.TryParseExact(strValue, "yyyy-MM-ddTHH:mm:ss", null, System.Globalization.DateTimeStyles.None, out _))
            {
                return null;
            }
        }
        else if (value is DateTime)
        {
            return null;
        }

        return new MetadataValidationError
        {
            Field = fieldName,
            Message = $"Field '{fieldName}' must be a valid date, but got {value.GetType().Name}."
        };
    }

    private MetadataValidationError? ValidateArray(string fieldName, IEnumerable<object> array, FieldSchema schema)
    {
        // If array type is specified, validate each element
        // For now, just check it's an array - element type validation can be extended later
        return null;
    }

    private static MetadataSchema ParseSchemaFromDictionary(Dictionary<string, object> schemaDict)
    {
        var schema = new MetadataSchema();

        if (schemaDict.TryGetValue("fields", out var fieldsObj) && fieldsObj is Dictionary<object, object> fieldsDict)
        {
            foreach (var kvp in fieldsDict)
            {
                var fieldName = kvp.Key.ToString() ?? string.Empty;
                if (kvp.Value is Dictionary<object, object> fieldDef)
                {
                    var fieldSchema = new FieldSchema { Name = fieldName };

                    if (fieldDef.TryGetValue("type", out var typeObj))
                    {
                        fieldSchema.Type = typeObj?.ToString() ?? "string";
                    }

                    if (fieldDef.TryGetValue("required", out var requiredObj))
                    {
                        fieldSchema.Required = requiredObj is bool b ? b : 
                                               bool.TryParse(requiredObj?.ToString(), out bool parsed) && parsed;
                    }

                    if (fieldDef.TryGetValue("pattern", out var patternObj))
                    {
                        fieldSchema.Pattern = patternObj?.ToString();
                    }

                    if (fieldDef.TryGetValue("minLength", out var minLengthObj))
                    {
                        fieldSchema.MinLength = minLengthObj?.ToString();
                    }

                    if (fieldDef.TryGetValue("maxLength", out var maxLengthObj))
                    {
                        fieldSchema.MaxLength = maxLengthObj?.ToString();
                    }

                    if (fieldDef.TryGetValue("allowedValues", out var allowedValuesObj))
                    {
                        if (allowedValuesObj is List<object> allowedList)
                        {
                            fieldSchema.AllowedValues = allowedList.Select(v => v?.ToString() ?? string.Empty).ToList();
                        }
                    }

                    schema.Fields[fieldName] = fieldSchema;
                }
            }
        }

        return schema;
    }
}

