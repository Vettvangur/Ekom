using System.Globalization;

namespace Ekom.Models.Comparers
{
    internal class SemiNumericComparer : IComparer<string>
    {
        // No thousands separators: "1,5" and "1.5" both mean one and a half.
        private const NumberStyles DecimalStyles = NumberStyles.AllowDecimalPoint
                                                   | NumberStyles.AllowLeadingSign
                                                   | NumberStyles.AllowLeadingWhite
                                                   | NumberStyles.AllowTrailingWhite;

        public static bool IsDecimal(string value)
        {
            return TryParseDecimal(value, out _);
        }

        /// <summary>
        /// Parses a value written with either '.' or ',' as the decimal separator,
        /// independent of the current culture.
        /// </summary>
        public static bool TryParseDecimal(string? value, out decimal result)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                result = 0;
                return false;
            }

            return decimal.TryParse(value.Replace(',', '.'), DecimalStyles, CultureInfo.InvariantCulture, out result);
        }

        /// <inheritdoc />
        public int Compare(string s1, string s2)
        {
            const int S1GreaterThanS2 = 1;
            const int S2GreaterThanS1 = -1;

            bool IsDecimal1 = TryParseDecimal(s1, out decimal i1);
            bool IsDecimal2 = TryParseDecimal(s2, out decimal i2);

            if (IsDecimal1 && IsDecimal2)
            {
                if (i1 > i2)
                {
                    return S1GreaterThanS2;
                }

                if (i1 < i2)
                {
                    return S2GreaterThanS1;
                }

                return 0;
            }

            if (IsDecimal1)
            {
                return S2GreaterThanS1;
            }

            if (IsDecimal2)
            {
                return S1GreaterThanS2;
            }

            return string.Compare(s1, s2, true, CultureInfo.InvariantCulture);
        }
    }
}
