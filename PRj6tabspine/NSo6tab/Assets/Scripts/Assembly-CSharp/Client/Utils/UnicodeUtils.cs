using System;
using System.Text;

namespace Client.Utils
{
    public static class UnicodeUtils
    {
        public static int getLength(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int count = 0;
            for (int i = 0; i < text.Length; i++)
            {
                count++;
                if (char.IsSurrogatePair(text, i))
                {
                    i++;
                }
            }
            return count;
        }

        public static string toNFC(string text)
        {
            if (text == null) return null;
            return text.Normalize(NormalizationForm.FormC);
        }
    }
}
