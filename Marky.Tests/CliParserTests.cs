using Marky;
using Xunit;

namespace Marky.Tests;

public class CliParserTests
{
    [Fact]
    public void Parse_ServeFlag_ShouldEnableWatchAndSetPort()
    {
        var dummyFile = Path.GetTempFileName();
        try 
        {
            var args = new[] { dummyFile, "--serve", "--port", "9000" };
            var result = CliParser.Parse(args);

            Assert.True(result.Serve);
            Assert.True(result.Watch);
            Assert.Equal(9000, result.Port);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_ServeFlag_ShouldUseDefaultPort()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--serve" };
            var result = CliParser.Parse(args);

            Assert.True(result.Serve);
            Assert.Equal(8080, result.Port);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_ExternalLinksFlag_ShouldEnableExternalLinks()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--external-links" };
            var result = CliParser.Parse(args);

            Assert.True(result.OpenExternalLinksInNewTab);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_NoExternalLinksFlag_ShouldDisableExternalLinks()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--no-external-links" };
            var result = CliParser.Parse(args);

            Assert.False(result.OpenExternalLinksInNewTab);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_NoFlag_ShouldDefaultToExternalLinksEnabled()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile };
            var result = CliParser.Parse(args);

            Assert.True(result.OpenExternalLinksInNewTab);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_LastFlagWins_WhenBothExternalLinksFlagsProvided()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            // --external-links then --no-external-links: should be false
            var args1 = new[] { dummyFile, "--external-links", "--no-external-links" };
            var result1 = CliParser.Parse(args1);
            Assert.False(result1.OpenExternalLinksInNewTab);

            // --no-external-links then --external-links: should be true
            var args2 = new[] { dummyFile, "--no-external-links", "--external-links" };
            var result2 = CliParser.Parse(args2);
            Assert.True(result2.OpenExternalLinksInNewTab);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_ExternalLinksFlag_ShouldBeCaseInsensitive()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--EXTERNAL-LINKS" };
            var result = CliParser.Parse(args);

            Assert.True(result.OpenExternalLinksInNewTab);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_SchemaOption_ShouldSetSchemaFile()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var schemaFile = Path.GetTempFileName();
            try
            {
                var args = new[] { dummyFile, "--schema", schemaFile };
                var result = CliParser.Parse(args);

                Assert.True(result.IsValid);
                Assert.Equal(schemaFile, result.SchemaFile);
            }
            finally
            {
                if (File.Exists(schemaFile)) File.Delete(schemaFile);
            }
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_StrictValidationOption_ShouldSetStrictValidation()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--strict-validation" };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.True(result.StrictValidation);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_SchemaAndStrictValidation_ShouldSetBoth()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var schemaFile = Path.GetTempFileName();
            try
            {
                var args = new[] { dummyFile, "--schema", schemaFile, "--strict-validation" };
                var result = CliParser.Parse(args);

                Assert.True(result.IsValid);
                Assert.Equal(schemaFile, result.SchemaFile);
                Assert.True(result.StrictValidation);
            }
            finally
            {
                if (File.Exists(schemaFile)) File.Delete(schemaFile);
            }
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_NoPrevNextFlag_ShouldDisablePrevNext()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--no-prev-next" };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.False(result.EnablePrevNext);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_AnchorLinksFlag_ShouldEnableAnchorLinks()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--anchor-links" };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.True(result.AnchorLinks);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_WithoutNoPrevNextFlag_ShouldEnablePrevNextByDefault()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.True(result.EnablePrevNext);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_NoAnchorLinksFlag_ShouldDefaultToFalse()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.False(result.AnchorLinks);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_OrderByFlag_WithPathValue_ShouldSetPrevNextOrderBy()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--order-by", "path" };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.Equal("path", result.PrevNextOrderBy);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_OrderByFlag_WithTitleValue_ShouldSetPrevNextOrderBy()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--order-by", "title" };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.Equal("title", result.PrevNextOrderBy);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_OrderByFlag_WithOrderValue_ShouldSetPrevNextOrderBy()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--order-by", "order" };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.Equal("order", result.PrevNextOrderBy);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_WithoutOrderByFlag_ShouldDefaultToPath()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.Equal("path", result.PrevNextOrderBy);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_CombinedFlags_NoPrevNextAndOrderBy_ShouldRespectBoth()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--no-prev-next", "--order-by", "title" };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.False(result.EnablePrevNext);
            Assert.Equal("title", result.PrevNextOrderBy);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_OrderByWithDirectory_ShouldWorkWithSiteMode()
    {
        var dummyDir = Path.Combine(Path.GetTempPath(), $"marky_cli_test_{Guid.NewGuid()}");
        Directory.CreateDirectory(dummyDir);
        try
        {
            var args = new[] { dummyDir, "--order-by", "order" };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.Equal("order", result.PrevNextOrderBy);
            Assert.Equal(dummyDir, result.InputFile);
        }
        finally
        {
            if (Directory.Exists(dummyDir)) Directory.Delete(dummyDir, true);
        }
    }

    [Fact]
    public void Parse_MultipleFlags_ShouldParseAllCorrectly()
    {
        var dummyDir = Path.Combine(Path.GetTempPath(), $"marky_cli_test_{Guid.NewGuid()}");
        Directory.CreateDirectory(dummyDir);
        try
        {
            var args = new[] { 
                dummyDir, 
                "--serve", 
                "--port", "9000", 
                "--order-by", "title",
                "--copy-assets",
                "--toc"
            };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.True(result.Serve);
            Assert.Equal(9000, result.Port);
            Assert.Equal("title", result.PrevNextOrderBy);
            Assert.True(result.CopyAssets);
            Assert.True(result.GenerateToc);
            Assert.True(result.EnablePrevNext); // Default should be true
        }
        finally
        {
            if (Directory.Exists(dummyDir)) Directory.Delete(dummyDir, true);
        }
    }

    [Fact]
    public void Parse_NumberHeadingsFlag_ShouldEnableHeadingNumbering()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--number-headings" };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.True(result.NumberHeadings);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_WithoutNumberHeadingsFlag_ShouldDefaultToDisabled()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.False(result.NumberHeadings);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_HeadingStartLevelFlag_ShouldSetStartLevel()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--number-headings", "--heading-start-level", "2" };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.True(result.NumberHeadings);
            Assert.Equal(2, result.NumberHeadingsStartLevel);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_HeadingStartLevelFlag_InvalidValue_ShouldReturnInvalid()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--heading-start-level", "7" };
            var result = CliParser.Parse(args);

            Assert.False(result.IsValid);
            Assert.Contains("start level", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_HeadingStartLevelFlag_InvalidNonNumeric_ShouldReturnInvalid()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--heading-start-level", "abc" };
            var result = CliParser.Parse(args);

            Assert.False(result.IsValid);
            Assert.Contains("start level", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_HeadingDepthFlag_ShouldSetDepth()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--number-headings", "--heading-depth", "3" };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.True(result.NumberHeadings);
            Assert.Equal(3, result.NumberHeadingsDepth);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_HeadingDepthFlag_InvalidValue_ShouldReturnInvalid()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--heading-depth", "0" };
            var result = CliParser.Parse(args);

            Assert.False(result.IsValid);
            Assert.Contains("depth", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_HeadingFormatFlag_ShouldSetFormat()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--number-headings", "--heading-format", "Section {0}: " };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.True(result.NumberHeadings);
            Assert.Equal("Section {0}: ", result.NumberHeadingsFormat);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_DefaultHeadingNumberingValues_ShouldUseDefaults()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--number-headings" };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.True(result.NumberHeadings);
            Assert.Equal(1, result.NumberHeadingsStartLevel);
            Assert.Equal(6, result.NumberHeadingsDepth);
            Assert.Null(result.NumberHeadingsFormat);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_AllHeadingNumberingFlags_ShouldParseCorrectly()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { 
                dummyFile, 
                "--number-headings", 
                "--heading-start-level", "2", 
                "--heading-depth", "4",
                "--heading-format", "[{0}] "
            };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.True(result.NumberHeadings);
            Assert.Equal(2, result.NumberHeadingsStartLevel);
            Assert.Equal(4, result.NumberHeadingsDepth);
            Assert.Equal("[{0}] ", result.NumberHeadingsFormat);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_HeadingNumberingFlags_ShouldBeCaseInsensitive()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--NUMBER-HEADINGS", "--HEADING-START-LEVEL", "2" };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.True(result.NumberHeadings);
            Assert.Equal(2, result.NumberHeadingsStartLevel);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }

    [Fact]
    public void Parse_AnchorLinksWithAutoIds_ShouldSetBothFlags()
    {
        var dummyFile = Path.GetTempFileName();
        try
        {
            var args = new[] { dummyFile, "--anchor-links", "--auto-ids" };
            var result = CliParser.Parse(args);

            Assert.True(result.IsValid);
            Assert.True(result.AnchorLinks);
            Assert.True(result.AutoGenerateHeaderIds);
        }
        finally
        {
            if (File.Exists(dummyFile)) File.Delete(dummyFile);
        }
    }
}
