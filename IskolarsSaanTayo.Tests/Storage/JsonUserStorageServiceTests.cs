using System.IO;
using IskolarsSaanTayo.Exceptions;
using IskolarsSaanTayo.Models;
using IskolarsSaanTayo.Storage.Impl;
using Xunit;

namespace IskolarsSaanTayo.Tests.Storage;

public class JsonUserStorageServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly JsonUserStorageService _service;

    public JsonUserStorageServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "IskolarsSaanTayo.Tests", Guid.NewGuid().ToString("N"));
        _service = new JsonUserStorageService(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ThrowsArgumentException_ForBlankDataDir(string? dataDir)
    {
        Assert.Throws<ArgumentException>(() => new JsonUserStorageService(dataDir!));
    }

    [Fact]
    public void SaveUser_PersistsUser_AndUsernameExistsIsCaseInsensitive()
    {
        _service.SaveUser(new UserData("u1", "Alice", "pass1", "alice@example.com"));

        Assert.True(_service.UsernameExists("alice"));
        Assert.True(_service.UsernameExists("ALICE"));
        Assert.False(_service.UsernameExists("bob"));
    }

    [Fact]
    public void GetUserData_ReturnsStoredUser_AndThrowsWhenMissing()
    {
        var user = new UserData("u1", "Alice", "pass1", "alice@example.com");
        _service.SaveUser(user);

        var loaded = _service.GetUserData("ALICE");

        Assert.Equal(user.UserId, loaded.UserId);
        Assert.Equal(user.Username, loaded.Username);
        Assert.Equal(user.Password, loaded.Password);
        Assert.Equal(user.Email, loaded.Email);

        Assert.Throws<UserNotFoundException>(() => _service.GetUserData("missing"));
    }

    [Fact]
    public void EmailExists_IsCaseInsensitiveAndTrimmed_AndNullReturnsFalse()
    {
        _service.SaveUser(new UserData("u1", "Alice", "pass1", "Alice@Example.com"));

        Assert.True(_service.EmailExists("alice@example.com"));
        Assert.True(_service.EmailExists("  ALICE@EXAMPLE.COM  "));
        Assert.False(_service.EmailExists("bob@example.com"));
        Assert.False(_service.EmailExists(null));
    }

    [Fact]
    public void EmailExists_ReturnsFalse_WhenDirectoryDoesNotExist()
    {
        Assert.False(_service.EmailExists("alice@example.com"));
    }

    [Fact]
    public void UpdatePassword_UpdatesMatchingUser_AndPreservesOtherFields()
    {
        _service.SaveUser(new UserData("u1", "alice", "oldpass", "alice@example.com"));
        _service.SaveUser(new UserData("u2", "bob", "bobpass", "bob@example.com"));

        _service.UpdatePassword("u1", "newpass");

        var updated = _service.GetUserData("alice");
        Assert.Equal("u1", updated.UserId);
        Assert.Equal("alice", updated.Username);
        Assert.Equal("newpass", updated.Password);
        Assert.Equal("alice@example.com", updated.Email);

        var untouched = _service.GetUserData("bob");
        Assert.Equal("bobpass", untouched.Password);
    }

    [Fact]
    public void Load_ReturnsUserById_AndNullWhenMissing()
    {
        Assert.Null(_service.Load("u1"));

        _service.SaveUser(new UserData("u1", "alice", "pass1", "alice@example.com"));

        var loaded = _service.Load("u1");
        Assert.NotNull(loaded);
        Assert.Equal("alice", loaded!.Username);

        Assert.Null(_service.Load("unknown-id"));
    }

    [Fact]
    public void Operations_ThrowArgumentException_ForEmptyUsername()
    {
        Assert.Throws<ArgumentException>(() => _service.UsernameExists(string.Empty));
        Assert.Throws<ArgumentException>(() => _service.GetUserData(string.Empty));
        Assert.Throws<ArgumentException>(() => _service.SaveUser(new UserData("u1", string.Empty, "pass1", "a@b.com")));
    }

    [Fact]
    public void CorruptJson_ThrowsStorageReadException()
    {
        Directory.CreateDirectory(_tempDir);
        File.WriteAllText(Path.Combine(_tempDir, "a.json"), "{ not valid json");

        Assert.Throws<StorageReadException>(() => _service.UsernameExists("alice"));
        Assert.Throws<StorageReadException>(() => _service.Load("u1"));
    }
}
