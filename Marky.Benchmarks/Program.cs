using BenchmarkDotNet.Running;
using Marky.Benchmarks;

public class Program
{
    public static void Main(string[] args)
    {
        BenchmarkRunner.Run<InlineRuleBenchmarks>();
    }
}