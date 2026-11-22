using System.Globalization;

namespace AmsRecords.FieldMeasurements;

public static class TurfLengthDisplay
{
    public const int GreenSpeedStoragePrecision = 2;
    public const int CuttingHeightStoragePrecision = 6;

    public static string GreenSpeed(decimal? value) => Format(value, 2, "0.00");
    public static string CuttingHeight(decimal? value) => Format(value, 3, "0.000");
    public static string Compact(decimal? value) => Compact(value, CultureInfo.CurrentCulture);
    public static string Compact(decimal? value, CultureInfo culture) => Format(value, 3, "0.###", culture);

    static string Format(decimal? value, int precision, string format, CultureInfo? culture = null)
        => value is { } amount
            ? amount.ToString(amount != 0m && Math.Round(amount, precision, MidpointRounding.AwayFromZero) == 0m
                ? "0.###E+0" : format, culture ?? CultureInfo.CurrentCulture)
            : string.Empty;
}
