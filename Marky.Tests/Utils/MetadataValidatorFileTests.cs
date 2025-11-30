using Marky.Utils;
using Xunit;

namespace Marky.Tests.Utils;

public class MetadataValidatorFileTests
{
    [Fact]
    public void FromSchemaFile_WithValidYamlSchema_ShouldLoadSchema()
    {
        // Arrange
        var tempFile = Path.GetTempFileName();
        try
        {
            var yamlContent = @"fields:
  title:
    type: string
    required: true
  publishedDate:
    type: date
    required: false";
            
            File.WriteAllText(tempFile, yamlContent);

            // Act
            var validator = MetadataValidator.FromSchemaFile(tempFile);

            // Assert
            Assert.NotNull(validator);
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    [Fact]
    public void FromSchemaFile_WithValidYamlSchema_ShouldValidateCorrectly()
    {
        // Arrange
        var tempFile = Path.GetTempFileName();
        try
        {
            var yamlContent = @"fields:
  title:
    type: string
    required: true
  views:
    type: number
    required: false";
            
            File.WriteAllText(tempFile, yamlContent);

            var validator = MetadataValidator.FromSchemaFile(tempFile);
            Assert.NotNull(validator);

            var metadata = new Dictionary<string, object>
            {
                ["title"] = "My Document",
                ["views"] = 42
            };

            // Act
            var result = validator!.Validate(metadata);

            // Assert
            Assert.True(result.IsValid);
            Assert.Empty(result.Errors);
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    [Fact]
    public void FromSchemaFile_WithValidYamlSchemaAndStrictMode_ShouldEnableStrictMode()
    {
        // Arrange
        var tempFile = Path.GetTempFileName();
        try
        {
            var yamlContent = @"fields:
  title:
    type: string
    required: true";
            
            File.WriteAllText(tempFile, yamlContent);

            var validator = MetadataValidator.FromSchemaFile(tempFile, strictMode: true);
            Assert.NotNull(validator);

            var metadata = new Dictionary<string, object>
            {
                ["title"] = "My Document",
                ["unknownField"] = "should be rejected"
            };

            // Act
            var result = validator!.Validate(metadata);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.Field == "unknownField");
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    [Fact]
    public void FromSchemaFile_WithInvalidFile_ShouldReturnNull()
    {
        // Arrange
        var nonExistentFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".yaml");

        // Act
        var validator = MetadataValidator.FromSchemaFile(nonExistentFile);

        // Assert
        Assert.Null(validator);
    }

    [Fact]
    public void FromSchemaFile_WithInvalidYaml_ShouldReturnNull()
    {
        // Arrange
        var tempFile = Path.GetTempFileName();
        try
        {
            var invalidYaml = @"invalid: yaml: content: [";
            File.WriteAllText(tempFile, invalidYaml);

            // Act
            var validator = MetadataValidator.FromSchemaFile(tempFile);

            // Assert
            Assert.Null(validator);
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    [Fact]
    public void FromSchemaFile_WithComplexSchema_ShouldLoadAllFields()
    {
        // Arrange
        var tempFile = Path.GetTempFileName();
        try
        {
            var yamlContent = @"fields:
  title:
    type: string
    required: true
    maxLength: ""200""
  email:
    type: string
    required: true
    pattern: '^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$'
  status:
    type: string
    required: false
    allowedValues: [draft, published, archived]
  tags:
    type: array
    required: false
  views:
    type: number
    required: false
  isPublished:
    type: boolean
    required: false
  description:
    type: string
    minLength: ""10""
    maxLength: ""500""";
            
            File.WriteAllText(tempFile, yamlContent);

            // Act
            var validator = MetadataValidator.FromSchemaFile(tempFile);

            // Assert
            Assert.NotNull(validator);

            var metadata = new Dictionary<string, object>
            {
                ["title"] = "My Document",
                ["email"] = "test@example.com",
                ["status"] = "published",
                ["tags"] = new List<object> { "tag1", "tag2" },
                ["views"] = 100,
                ["isPublished"] = true,
                ["description"] = "This is a valid description that meets length requirements"
            };

            var result = validator!.Validate(metadata);
            Assert.True(result.IsValid);
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }
}

