using System;
using System.Text.RegularExpressions;

namespace Client.Utils
{
    public static class TextNormalizer
    {
        private static readonly Regex MultipleSpacesRegex = new Regex(@"\s+", RegexOptions.Compiled);

        public static string normalizeName(string name)
        {
            if (name == null) return null;
            string nfc = UnicodeUtils.toNFC(name);
            return MultipleSpacesRegex.Replace(nfc, " ").Trim();
        }
    }
}
