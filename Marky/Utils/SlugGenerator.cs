using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Marky.Utils;

/// <summary>
/// Utility class for generating URL-friendly slug IDs from text.
/// Handles unicode characters, special characters, spaces, and edge cases.
/// </summary>
public static class SlugGenerator
{
    /// <summary>
    /// Generates a URL-friendly slug from the input text.
    /// </summary>
    /// <param name="text">The text to convert to a slug.</param>
    /// <returns>A URL-friendly slug string.</returns>
    public static string Generate(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "header";
        }

        // Normalize unicode characters (e.g., é -> e, ñ -> n)
        var normalized = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();

        foreach (var c in normalized)
        {
            var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
            
            // Keep letters and digits
            if (unicodeCategory == UnicodeCategory.LowercaseLetter ||
                unicodeCategory == UnicodeCategory.UppercaseLetter ||
                unicodeCategory == UnicodeCategory.DecimalDigitNumber)
            {
                sb.Append(char.ToLowerInvariant(c));
            }
            // Convert spaces and various whitespace to hyphens
            else if (unicodeCategory == UnicodeCategory.SpaceSeparator ||
                     unicodeCategory == UnicodeCategory.LineSeparator ||
                     unicodeCategory == UnicodeCategory.ParagraphSeparator)
            {
                // Only add hyphen if previous character is not already a hyphen
                if (sb.Length > 0 && sb[sb.Length - 1] != '-')
                {
                    sb.Append('-');
                }
            }
            // Handle some common special characters that should become hyphens
            else if (c == '_' || c == '.' || c == '/' || c == '\\')
            {
                if (sb.Length > 0 && sb[sb.Length - 1] != '-')
                {
                    sb.Append('-');
                }
            }
            // Remove all other characters (special chars, punctuation, etc.)
        }

        var slug = sb.ToString();

        // Remove leading and trailing hyphens
        slug = slug.Trim('-');

        // Collapse multiple consecutive hyphens into one
        slug = Regex.Replace(slug, @"-+", "-");

        // If the result is empty after processing, return a default value
        if (string.IsNullOrEmpty(slug))
        {
            return "header";
        }

        // Limit length to reasonable size (255 characters for URL safety)
        if (slug.Length > 255)
        {
            slug = slug.Substring(0, 255);
            // Remove trailing hyphen if we cut in the middle
            slug = slug.TrimEnd('-');
        }

        return slug;
    }

    /// <summary>
    /// Generates a unique slug by appending a numeric suffix if the base slug already exists.
    /// </summary>
    /// <param name="baseSlug">The base slug to make unique.</param>
    /// <param name="usedIds">A set of IDs that have already been used.</param>
    /// <returns>A unique slug that doesn't exist in usedIds.</returns>
    public static string GenerateUnique(string baseSlug, HashSet<string> usedIds)
    {
        if (usedIds == null || !usedIds.Contains(baseSlug))
        {
            return baseSlug;
        }

        var counter = 1;
        string uniqueSlug;
        
        do
        {
            uniqueSlug = $"{baseSlug}-{counter}";
            counter++;
        } while (usedIds.Contains(uniqueSlug));

        return uniqueSlug;
    }
}

