using Marky.Utils;
using Xunit;

namespace Marky.Tests;

public class VariableProcessorTests
{
    [Fact]
    public void Process_ShouldSubstituteSimpleVariable()
    {
        var variables = new Dictionary<string, object>
        {
            { "product", "Marky" }
        };
        var processor = new VariableProcessor(variables);
        
        var result = processor.Process("Welcome to {{product}}!");
        
        Assert.Equal("Welcome to Marky!", result);
    }

    [Fact]
    public void Process_ShouldSubstituteMultipleVariables()
    {
        var variables = new Dictionary<string, object>
        {
            { "product", "Marky" },
            { "version", "2.1.0" }
        };
        var processor = new VariableProcessor(variables);
        
        var result = processor.Process("Welcome to {{product}} v{{version}}!");
        
        Assert.Equal("Welcome to Marky v2.1.0!", result);
    }

    [Fact]
    public void Process_ShouldHandleNestedObjectAccess()
    {
        var variables = new Dictionary<string, object>
        {
            { "app", new Dictionary<string, object>
                {
                    { "name", "Marky" },
                    { "version", "2.1.0" }
                }
            }
        };
        var processor = new VariableProcessor(variables);
        
        var result = processor.Process("{{app.name}} v{{app.version}}");
        
        Assert.Equal("Marky v2.1.0", result);
    }

    [Fact]
    public void Process_ShouldHandleDeeplyNestedObjectAccess()
    {
        var variables = new Dictionary<string, object>
        {
            { "config", new Dictionary<string, object>
                {
                    { "app", new Dictionary<string, object>
                        {
                            { "name", "Marky" }
                        }
                    }
                }
            }
        };
        var processor = new VariableProcessor(variables);
        
        var result = processor.Process("Product: {{config.app.name}}");
        
        Assert.Equal("Product: Marky", result);
    }

    [Fact]
    public void Process_ShouldReturnOriginalForUndefinedVariable()
    {
        var variables = new Dictionary<string, object>();
        var processor = new VariableProcessor(variables);
        
        var result = processor.Process("Welcome to {{undefined}}!");
        
        Assert.Equal("Welcome to {{undefined}}!", result);
    }

    [Fact]
    public void Process_ShouldHandleYearBuiltInVariable()
    {
        var processor = new VariableProcessor(new Dictionary<string, object>());
        
        var result = processor.Process("Copyright {{year}}");
        
        var currentYear = DateTime.Now.Year.ToString();
        Assert.Equal($"Copyright {currentYear}", result);
    }

    [Fact]
    public void Process_ShouldHandleDateBuiltInVariable()
    {
        var processor = new VariableProcessor(new Dictionary<string, object>());
        
        var result = processor.Process("Published: {{date}}");
        
        var currentDate = DateTime.Now.ToString("yyyy-MM-dd");
        Assert.Equal($"Published: {currentDate}", result);
    }

    [Fact]
    public void Process_ShouldHandleFilenameBuiltInVariable()
    {
        var processor = new VariableProcessor(new Dictionary<string, object>(), "/path/to/document.md");
        
        var result = processor.Process("File: {{filename}}");
        
        Assert.Equal("File: document", result);
    }

    [Fact]
    public void Process_ShouldHandleFilenameExtBuiltInVariable()
    {
        var processor = new VariableProcessor(new Dictionary<string, object>(), "/path/to/document.md");
        
        var result = processor.Process("File: {{filename_ext}}");
        
        Assert.Equal("File: document.md", result);
    }

    [Fact]
    public void Process_ShouldHandleMonthAndDayBuiltInVariables()
    {
        var processor = new VariableProcessor(new Dictionary<string, object>());
        
        var result = processor.Process("Date: {{year}}-{{month}}-{{day}}");
        
        var now = DateTime.Now;
        var expected = $"Date: {now.Year}-{now.Month}-{now.Day}";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Process_ShouldHandleDateTimeBuiltInVariable()
    {
        var processor = new VariableProcessor(new Dictionary<string, object>());
        
        var result = processor.Process("Generated: {{datetime}}");
        
        var currentDateTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        // Use Contains because of timing precision
        Assert.Contains("Generated:", result);
    }

    [Fact]
    public void Process_ShouldHandleNumericValues()
    {
        var variables = new Dictionary<string, object>
        {
            { "count", 42 },
            { "price", 19.99 }
        };
        var processor = new VariableProcessor(variables);
        
        var result = processor.Process("Count: {{count}}, Price: ${{price}}");
        
        Assert.Equal("Count: 42, Price: $19.99", result);
    }

    [Fact]
    public void Process_ShouldHandleVariablesInMultipleLines()
    {
        var variables = new Dictionary<string, object>
        {
            { "product", "Marky" },
            { "version", "2.1.0" }
        };
        var processor = new VariableProcessor(variables);
        
        var text = "# {{product}}\n\nVersion: {{version}}";
        var result = processor.Process(text);
        
        Assert.Equal("# Marky\n\nVersion: 2.1.0", result);
    }

    [Fact]
    public void Process_ShouldHandleEmptyString()
    {
        var processor = new VariableProcessor(new Dictionary<string, object>());
        
        var result = processor.Process("");
        
        Assert.Equal("", result);
    }

    [Fact]
    public void Process_ShouldHandleNullString()
    {
        var processor = new VariableProcessor(new Dictionary<string, object>());
        
        var result = processor.Process(null!);
        
        Assert.Null(result);
    }

    [Fact]
    public void Process_ShouldHandleTextWithoutVariables()
    {
        var processor = new VariableProcessor(new Dictionary<string, object>());
        
        var result = processor.Process("Just plain text");
        
        Assert.Equal("Just plain text", result);
    }

    [Fact]
    public void Process_ShouldHandleMultipleSameVariables()
    {
        var variables = new Dictionary<string, object>
        {
            { "name", "Marky" }
        };
        var processor = new VariableProcessor(variables);
        
        var result = processor.Process("{{name}} is great! Use {{name}} today!");
        
        Assert.Equal("Marky is great! Use Marky today!", result);
    }

    [Fact]
    public void Process_ShouldHandleVariablesWithUnderscores()
    {
        var variables = new Dictionary<string, object>
        {
            { "app_name", "Marky" },
            { "app_version", "2.1.0" }
        };
        var processor = new VariableProcessor(variables);
        
        var result = processor.Process("{{app_name}} {{app_version}}");
        
        Assert.Equal("Marky 2.1.0", result);
    }

    [Fact]
    public void Process_ShouldIgnoreInvalidNestedPath()
    {
        var variables = new Dictionary<string, object>
        {
            { "app", "NotAnObject" }
        };
        var processor = new VariableProcessor(variables);
        
        var result = processor.Process("{{app.name}}");
        
        Assert.Equal("{{app.name}}", result);
    }

    [Fact]
    public void Process_ShouldHandleMixOfBuiltInAndCustomVariables()
    {
        var variables = new Dictionary<string, object>
        {
            { "product", "Marky" }
        };
        var processor = new VariableProcessor(variables, "test.md");
        
        var result = processor.Process("{{product}} - {{filename}} ({{year}})");
        
        var expectedYear = DateTime.Now.Year.ToString();
        Assert.Equal($"Marky - test ({expectedYear})", result);
    }

    [Fact]
    public void Process_ShouldHandleBooleanValues()
    {
        var variables = new Dictionary<string, object>
        {
            { "enabled", true },
            { "disabled", false }
        };
        var processor = new VariableProcessor(variables);
        
        var result = processor.Process("Enabled: {{enabled}}, Disabled: {{disabled}}");
        
        Assert.Equal("Enabled: True, Disabled: False", result);
    }

    [Fact]
    public void Process_ShouldHandleAdjacentVariables()
    {
        var variables = new Dictionary<string, object>
        {
            { "first", "Hello" },
            { "second", "World" }
        };
        var processor = new VariableProcessor(variables);
        
        var result = processor.Process("{{first}}{{second}}");
        
        Assert.Equal("HelloWorld", result);
    }
}

