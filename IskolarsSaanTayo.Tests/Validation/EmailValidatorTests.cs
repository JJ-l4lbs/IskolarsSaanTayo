using IskolarsSaanTayo.Validation;
using Xunit;

namespace IskolarsSaanTayo.Tests.Validation;

public class EmailValidatorTests
{
    [Theory]
    [InlineData("user@example.com")]
    [InlineData("student@pup.edu.ph")]
    [InlineData("  user@example.com  ")]
    [InlineData("first.last@mail.example.com")]
    public void IsValid_ReturnsTrue_ForValidEmails(string email)
    {
        Assert.True(EmailValidator.IsValid(email));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("user @example.com")]
    [InlineData("userexample.com")]
    [InlineData("user@@example.com")]
    [InlineData("user@example.com@extra.com")]
    [InlineData("@example.com")]
    [InlineData("user@localhost")]
    [InlineData("a@.com")]
    [InlineData("user@example.com.")]
    [InlineData("user@example.")]
    public void IsValid_ReturnsFalse_ForInvalidEmails(string? email)
    {
        Assert.False(EmailValidator.IsValid(email));
    }
}
