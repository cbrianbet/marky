using Marky.Utils;

namespace Marky.Tests;

public class AttributeListTests
{
    [Fact]
    public void ToHtmlAttributes_HtmlEncodesAttributeValues()
    {
        var attrs = new AttributeList
        {
            Id = "id\"with&bad<chars>",
        };

        attrs.Classes.Add("cls\"one&two");
        attrs.Attributes["data-x"] = "5 > 3 & \"yes\"";

        var result = attrs.ToHtmlAttributes();

        // id value encoded
        Assert.Contains("id=\"id&quot;with&amp;bad&lt;chars&gt;\"", result);

        // class value encoded
        Assert.Contains("class=\"cls&quot;one&amp;two\"", result);

        // arbitrary attribute encoded
        Assert.Contains("data-x=\"5 &gt; 3 &amp; &quot;yes&quot;\"", result);
    }

}