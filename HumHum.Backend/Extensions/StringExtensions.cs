using System.IO;
using System.Linq;

namespace HumHum.Backend.Extensions
{
    public static class StringExtensions
    {
        public static string RemoveWhitespaces(this string value)
        {
            return new string(value.ToCharArray().Where(c => !char.IsWhiteSpace(c)).ToArray());
        }

        public static string SubstringSafely(this string value, int startIndex, int length)
        {
            try
            {
                return value.Substring(startIndex, length);
            }
            catch
            {

            }

            return null;
        }

        public static bool IsValidFileName(this string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            return value.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
        }
    }
}
