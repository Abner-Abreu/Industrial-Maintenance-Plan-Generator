using System.Globalization;

namespace IndustrialPlanGenerator.Web.Client.Components.Table;

/// <summary>
/// "Natural" alphanumeric ordering: runs of digits are compared as numbers
/// ("A2" &lt; "A10", "9" &lt; "10") and the remaining text is compared using the culture, ignoring case.
/// </summary>
public sealed class NaturalStringComparer(CultureInfo culture, CompareOptions options = CompareOptions.IgnoreCase)
    : IComparer<string?>
{
    private readonly CompareInfo _compareInfo = culture.CompareInfo;

    public static NaturalStringComparer ForCurrentCulture() => new(CultureInfo.CurrentCulture);

    public int Compare(string? x, string? y)
    {
        if (ReferenceEquals(x, y)) return 0;
        if (x is null) return -1;
        if (y is null) return 1;

        int i = 0, j = 0;
        while (i < x.Length && j < y.Length)
        {
            var digitX = char.IsAsciiDigit(x[i]);
            var digitY = char.IsAsciiDigit(y[j]);

            if (digitX && digitY)
            {
                var startX = i;
                while (i < x.Length && char.IsAsciiDigit(x[i])) i++;
                var startY = j;
                while (j < y.Length && char.IsAsciiDigit(y[j])) j++;

                // Without leading zeros: more digits = larger number; same length = direct comparison.
                var numX = x.AsSpan(startX, i - startX).TrimStart('0');
                var numY = y.AsSpan(startY, j - startY).TrimStart('0');

                var byLength = numX.Length.CompareTo(numY.Length);
                if (byLength != 0) return byLength;

                var byDigits = numX.SequenceCompareTo(numY);
                if (byDigits != 0) return byDigits;
            }
            else if (digitX != digitY)
            {
                // Digit versus letter: decided by comparing the characters using the culture.
                var mixed = _compareInfo.Compare(x.AsSpan(i, 1), y.AsSpan(j, 1), options);
                if (mixed != 0) return mixed;
                i++;
                j++;
            }
            else
            {
                var startX = i;
                while (i < x.Length && !char.IsAsciiDigit(x[i])) i++;
                var startY = j;
                while (j < y.Length && !char.IsAsciiDigit(y[j])) j++;

                var text = _compareInfo.Compare(x.AsSpan(startX, i - startX), y.AsSpan(startY, j - startY), options);
                if (text != 0) return text;
            }
        }

        // If one string is a prefix of the other, the shorter one goes first.
        return (x.Length - i).CompareTo(y.Length - j);
    }
}