using System;
using System.Globalization;

namespace Client.Utils
{
    public class NameValidator
    {
        public class ValidationResult
        {
            private readonly bool valid;
            private readonly string errorMessage;

            public ValidationResult(bool valid, string errorMessage)
            {
                this.valid = valid;
                this.errorMessage = errorMessage;
            }

            public bool isValid()
            {
                return valid;
            }

            public string getErrorMessage()
            {
                return errorMessage;
            }
        }

        public static ValidationResult validate(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return new ValidationResult(false, "Tên không được để trống.");
            }

            string normalized = TextNormalizer.normalizeName(name);
            if (string.IsNullOrEmpty(normalized))
            {
                return new ValidationResult(false, "Tên không được để trống.");
            }

            int length = UnicodeUtils.getLength(normalized);
            if (length < 2 || length > 20)
            {
                return new ValidationResult(false, "Tên chỉ cho phép từ 2 đến 20 ký tự.");
            }

            if (normalized.ToLower().Contains("admin"))
            {
                return new ValidationResult(false, "Tên không hợp lệ.");
            }

            for (int i = 0; i < normalized.Length; )
            {
                int codePoint;
                int charCount;
                if (char.IsSurrogatePair(normalized, i))
                {
                    codePoint = char.ConvertToUtf32(normalized, i);
                    charCount = 2;
                }
                else
                {
                    codePoint = normalized[i];
                    charCount = 1;
                }

                if (!isValidCodePoint(codePoint))
                {
                    return new ValidationResult(false, "Tên chứa ký tự không hợp lệ hoặc không được hỗ trợ!");
                }
                i += charCount;
            }

            return new ValidationResult(true, null);
        }

        private static bool isValidCodePoint(int cp)
        {
            if (cp == ' ')
            {
                return true;
            }
            if (cp == '_' || cp == '.' || cp == '\'' || cp == '★' || cp == '☆' || cp == '❤' || cp == '✿' || cp == '☯' || cp == '♛' || cp == '♕')
            {
                return true;
            }

            string utf32Str = char.ConvertFromUtf32(cp);
            UnicodeCategory cat = CharUnicodeInfo.GetUnicodeCategory(utf32Str, 0);

            bool isLetter = (cat == UnicodeCategory.UppercaseLetter ||
                             cat == UnicodeCategory.LowercaseLetter ||
                             cat == UnicodeCategory.TitlecaseLetter ||
                             cat == UnicodeCategory.ModifierLetter ||
                             cat == UnicodeCategory.OtherLetter);

            bool isMark = (cat == UnicodeCategory.NonSpacingMark ||
                           cat == UnicodeCategory.SpacingCombiningMark ||
                           cat == UnicodeCategory.EnclosingMark);

            bool isDigit = (cat == UnicodeCategory.DecimalDigitNumber ||
                            cat == UnicodeCategory.LetterNumber ||
                            cat == UnicodeCategory.OtherNumber);

            return isLetter || isMark || isDigit;
        }
    }
}
