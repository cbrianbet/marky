using BenchmarkDotNet.Attributes;
using Marky.Rules;

namespace Marky.Benchmarks
{
    [MemoryDiagnoser]
    public class InlineRuleBenchmarks
    {
        private readonly BoldRule _boldRule = new();
        private readonly ItalicRule _italicRule = new();
        private readonly StrikethroughRule _strikethroughRule = new();
        private readonly InlineCodeRule _inlineCodeRule = new();
        private readonly LinkRule _linkRule = new();
        private readonly ImageRule _imageRule = new();
        private readonly MarkdownConverter _converter = new();

        private const string BoldText = "This is **bold** text.";
        private const string ItalicText = "This is *italic* text.";
        private const string StrikethroughText = "This is ~~struck through~~ text.";
        private const string InlineCodeText = "This is `inline code`.";
        private const string LinkText = "This is a [link](http://example.com).";
        private const string ImageText = "This is an ![alt text](image.jpg).";
        private const string ComplexDocumentText = """
This is a long and **complex** document designed to test the *performance* of the Marky parser.
It includes various inline elements like `inline code`, ~~strikethrough text~~, and combinations of ***bold and italic***.

Here's a [link to a website](https://www.example.com) with **bolded link text**. And here is another one with *italicized text*: [another link](https://www.google.com).

Of course, we need images too. Here's one: ![An alt text for an image](https://via.placeholder.com/150). And another one right after `some code` ![another image](https://via.placeholder.com/100).

Let's repeat some of these to increase the workload. This is **bold**, this is *italic*, this is `code`. This is **bold**, this is *italic*, this is `code`. This is **bold**, this is *italic*, this is `code`. This is **bold**, this is *italic*, this is `code`. This is **bold**, this is *italic*, this is `code`.

We also have to consider ~~strikethrough~~ again, and again ~~and again~~.
And what about a sentence with many things? Here is a **bold sentence** with an *italic word* and some `code snippets` and a [link](http://a.com) and an image ![img](i.png) and some ~~strikethrough~~.
""";

        [Benchmark]
        public void BoldRule() => _boldRule.Apply(BoldText);

        [Benchmark]
        public void ItalicRule() => _italicRule.Apply(ItalicText);

        [Benchmark]
        public void StrikethroughRule() => _strikethroughRule.Apply(StrikethroughText);

        [Benchmark]
        public void InlineCodeRule() => _inlineCodeRule.Apply(InlineCodeText);

        [Benchmark]
        public void LinkRule() => _linkRule.Apply(LinkText);

        [Benchmark]
        public void ImageRule() => _imageRule.Apply(ImageText);

        [Benchmark(Baseline = true)]
        public void ComplexDocument() => _converter.ApplyInlineRulesToContent(ComplexDocumentText);
    }
}
