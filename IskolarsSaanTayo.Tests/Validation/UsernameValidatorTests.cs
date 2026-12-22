using IskolarsSaanTayo.Validation;
using Xunit;

namespace IskolarsSaanTayo.Tests.Validation;

public class UsernameValidatorTests
{
    [Fact]
    public void Normalize_ReturnsNull_ForNull()
    {
        Assert.Null(UsernameValidator.Normalize(null));
    }

    [Theory]
    [InlineData("  UserName  ", "username")]
    [InlineData("ABC", "abc")]
    [InlineData("student1", "student1")]
    public void Normalize_TrimsAndLowercases(string input, string expected)
    {
        Assert.Equal(expected, UsernameValidator.Normalize(input));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("student1")]
    [InlineData("a1b2c3d4")]
    [InlineData("  AbC123  ")]
    public void IsValid_ReturnsTrue_ForValidUsernames(string username)
    {
        Assert.True(UsernameValidator.IsValid(username));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ab")]
    [InlineData("abcdefghi")]
    [InlineData("admin")]
    [InlineData("Admin1")]
    [InlineData("ADMINXYZ")]
    [InlineData("1abc")]
    [InlineData("ab_cd")]
    [InlineData("ab-cd")]
    [InlineData("abc def")]
    [InlineData("abc!")]
    public void IsValid_ReturnsFalse_ForInvalidUsernames(string? username)
    {
        Assert.False(UsernameValidator.IsValid(username));
    }
}
