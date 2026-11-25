using System;
using System.Globalization;

public static class NumberFormattingExtensions
{
    public static string ToStringKMB(this int value)
    {
        if (value >= 1000000000) return (value / 1000000000D).ToString("0.##") + "B";
        if (value >= 1000000) return (value / 1000000D).ToString("0.##") + "M";
        if (value >= 1000) return (value / 1000D).ToString("0.##") + "K";
        return value.ToString();
    }

    public static string ToStringKMB(this long value)
    {
        if (value >= 1000000000) return (value / 1000000000D).ToString("0.##") + "B";
        if (value >= 1000000) return (value / 1000000D).ToString("0.##") + "M";
        if (value >= 1000) return (value / 1000D).ToString("0.##") + "K";
        return value.ToString();
    }

    public static string ToStringKMB(this float value)
    {
        if (value >= 1000000000) return (value / 1000000000D).ToString("0.##") + "B";
        if (value >= 1000000) return (value / 1000000D).ToString("0.##") + "M";
        if (value >= 1000) return (value / 1000D).ToString("0.##") + "K";
        return value.ToString();
    }
    public static string ToStringKMB(this double value)
    {
        if (value >= 1000000000) return (value / 1000000000D).ToString("0.##") + "B";
        if (value >= 1000000) return (value / 1000000D).ToString("0.##") + "M";
        if (value >= 1000) return (value / 1000D).ToString("0.##") + "K";
        return value.ToString();
    }

}