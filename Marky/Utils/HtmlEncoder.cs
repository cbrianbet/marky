using System;
using System.Net;

namespace Marky.Utils
{
    public static class HtmlEncoder
    {
        public static string EncodeAttribute(string value)
        {
            if (value == null) return string.Empty;
            return WebUtility.HtmlEncode(value);
        }
    }
}