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
}
