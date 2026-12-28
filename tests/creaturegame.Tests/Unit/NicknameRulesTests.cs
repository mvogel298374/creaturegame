using creaturegame.Creatures;

namespace creaturegame.Tests.Unit;

// Rules: docs/PRODUCT_SPEC.md, "Nicknaming on acquisition".
public class NicknameRulesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Normalize_FallsBackToTheSpeciesName_OnANullBlankOrWhitespaceOnlyInput(string? raw)
    {
        Assert.Equal("PIKACHU", NicknameRules.Normalize(raw, "PIKACHU"));
    }

    [Fact]
    public void Normalize_TrimsSurroundingWhitespace()
    {
        Assert.Equal("Sparky", NicknameRules.Normalize("  Sparky  ", "PIKACHU"));
    }

    [Fact]
    public void Normalize_KeepsTheTypedCase()
    {
        Assert.Equal("Sparky", NicknameRules.Normalize("Sparky", "PIKACHU"));
        Assert.Equal("sparky", NicknameRules.Normalize("sparky", "PIKACHU"));
    }

    [Fact]
    public void Normalize_KeepsAnExactlyMaxLengthNickname()
    {
        string tenChars = "1234567890";
        Assert.Equal(10, tenChars.Length);
        Assert.Equal(tenChars, NicknameRules.Normalize(tenChars, "PIKACHU"));
    }

    [Fact]
    public void Normalize_TruncatesAnOverLengthNickname_RatherThanRejectingIt()
    {
        // Gen 1's own nickname-entry cap (Red/Blue) is 10 characters.
        Assert.Equal("1234567890", NicknameRules.Normalize("1234567890extra", "PIKACHU"));
    }
}
