using System.Globalization;
using System.Text;

namespace KidsFashionStore.Helpers
{
    public static class TextHelper
    {
        /// <summary>
        /// Chữ thường, bỏ dấu tiếng Việt (đ -> d), gộp khoảng trắng.
        /// Dùng để tìm kiếm không phân biệt dấu: "vay" tìm ra "Váy", "do bo" tìm ra "Đồ bộ".
        /// </summary>
        public static string Normalize(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            var s = text.Trim().ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(s.Length);
            bool lastSpace = false;
            foreach (var c in s)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                if (char.IsWhiteSpace(c))
                {
                    if (!lastSpace) sb.Append(' ');
                    lastSpace = true;
                    continue;
                }
                sb.Append(c);
                lastSpace = false;
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
