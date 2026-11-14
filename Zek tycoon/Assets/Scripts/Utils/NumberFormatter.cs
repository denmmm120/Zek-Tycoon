using System.Globalization;

/// <summary>Єдине форматування великих чисел для всього UI: 1.5K, 2.3M, 4B.</summary>
public static class NumberFormatter
{
    public static string Format(double number)
    {
        if (number >= 1_000_000_000_000) return (number / 1_000_000_000_000D).ToString("0.##", CultureInfo.InvariantCulture) + "T";
        if (number >= 1_000_000_000) return (number / 1_000_000_000D).ToString("0.##", CultureInfo.InvariantCulture) + "B";
        if (number >= 1_000_000) return (number / 1_000_000D).ToString("0.##", CultureInfo.InvariantCulture) + "M";
        if (number >= 1_000) return (number / 1_000D).ToString("0.##", CultureInfo.InvariantCulture) + "K";
        return number.ToString("0", CultureInfo.InvariantCulture);
    }
}
