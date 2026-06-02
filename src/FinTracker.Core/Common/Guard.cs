namespace FinTracker.Core.Common;

public static class Guard
{
    public static T NotNull<T>(T? value, string paramName) where T : class
    {
        ArgumentNullException.ThrowIfNull(value, paramName);
        return value;
    }

    public static string NotNullOrWhiteSpace(string? value, string paramName, int maxLength = 200)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Значение не может быть пустым.", paramName);
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new ArgumentException($"Длина не должна превышать {maxLength} символов.", paramName);
        return trimmed;
    }

    public static decimal Positive(decimal value, string paramName)
    {
        if (value <= 0m)
            throw new ArgumentOutOfRangeException(paramName, value, "Сумма должна быть больше нуля.");
        return value;
    }

    public static decimal NonNegative(decimal value, string paramName)
    {
        if (value < 0m)
            throw new ArgumentOutOfRangeException(paramName, value, "Значение не может быть отрицательным.");
        return value;
    }

    public static string HexColor(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "#1976D2";
        var v = value.Trim();
        if (v.Length != 7 || !v.StartsWith('#'))
            throw new ArgumentException("Цвет должен быть в формате #RRGGBB.", paramName);
        return v.ToUpperInvariant();
    }
}
