namespace creaturegame.Creatures;

/// <summary>Cleans up a typed nickname or player name (PRODUCT_SPEC.md); Gen 1's 10-character nickname cap is a plain constant.</summary>
public static class NicknameRules
{
    public const int MaxLength = 10;

    /// <summary>Trims and caps <paramref name="raw"/>; a blank input returns <paramref name="fallback"/>.</summary>
    public static string Normalize(string? raw, string fallback, int maxLength = MaxLength)
    {
        var trimmed = raw?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return fallback;
        return trimmed.Length > maxLength ? trimmed[..maxLength] : trimmed;
    }
}
