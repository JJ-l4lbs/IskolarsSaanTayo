using IskolarsSaanTayo.Validation;
using Xunit;

namespace IskolarsSaanTayo.Tests.Validation;

public class PasswordValidatorTests
{
    [Theory]
    [InlineData("1234")]
    [InlineData("longer-password")]
    [InlineData("  1234  ")]
    [InlineData("  abcde  ")]
    public void IsValid_ReturnsTrue_ForValidPasswords(string password)
    {
        Assert.True(PasswordValidator.IsValid(password));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("    ")]
    [InlineData("abc")]
    [InlineData("  abc  ")]
    public void IsValid_ReturnsFalse_ForInvalidPasswords(string? password)
    {
        Assert.False(PasswordValidator.IsValid(password));
    }
}
