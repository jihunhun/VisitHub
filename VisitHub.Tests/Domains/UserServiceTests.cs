using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using VisitHub.Domains.Users;
using VisitHub.Infrastructure.Data.Entities;
using VisitHub.Infrastructure.Data.UnitOfWork;
using VisitHub.Models;
using VisitHub.Tests.TestSupport;

namespace VisitHub.Tests.Domains;

public class UserServiceTests
{
    private readonly string _dbName = TestDb.NewName();
    private readonly FakeLogger<UserService> _logger = new();

    public UserServiceTests() => TestDb.SeedGrades(_dbName);

    private UserService CreateService(IUnitOfWork? uow = null)
        => new(uow ?? TestDb.CreateUnitOfWork(_dbName), new FakeHashProvider(), _logger,
            Options.Create(new AccountOptions { DefaultPassword = "configured-pw" }));

    private int SeedUser(string loginId = "id", string password = "pw", string? email = null, bool isActive = true)
    {
        using var db = TestDb.CreateContext(_dbName);
        var user = new User
        {
            LoginId = loginId,
            PasswordHash = "H:" + password,
            Name = "홍길동",
            Email = email,
            EmailVerified = email is not null,
            GradeId = 1,
            IsActive = isActive,
            InsertDate = DateTime.UtcNow,
        };
        db.Users.Add(user);
        db.SaveChanges();
        return user.UserId;
    }

    private static SignupModel Signup(string? mobile = "01012345678") => new()
    {
        LoginId = "newbie",
        Password = "pw1234",
        PasswordConfirm = "pw1234",
        Name = "신규",
        Email = "new@test.com",
        Mobile = mobile,
        EmailVerified = true,
    };

    [Fact]
    public async Task ValidateLoginAsync_WrongPassword_Returns2001()
    {
        SeedUser();

        var r = await CreateService().ValidateLoginAsync("id", "bad");

        Assert.Equal(ErrorCodes.LoginFailed, r.ErrorCode);
        Assert.Null(r.Data);
    }

    [Fact]
    public async Task ValidateLoginAsync_Valid_ReturnsUserDto()
    {
        SeedUser();

        var r = await CreateService().ValidateLoginAsync("id", "pw");

        Assert.True(r.IsSuccess);
        Assert.Equal("id", r.Data!.LoginId);
    }

    [Fact]
    public async Task SignupAsync_InvalidPhone_Returns1001AndSavesNothing()
    {
        var r = await CreateService().SignupAsync(Signup("123"));

        Assert.Equal(ErrorCodes.InvalidInput, r.ErrorCode);
        Assert.Equal("올바르지 않은 연락처입니다. (123)", r.Message);
        await using var db = TestDb.CreateContext(_dbName);
        Assert.Equal(0, await db.Users.CountAsync());
    }

    [Fact]
    public async Task SignupAsync_SaveFails_Returns9001()
    {
        var uow = new FailingSaveUnitOfWork(TestDb.CreateUnitOfWork(_dbName), new DbUpdateException("x"));

        var r = await CreateService(uow).SignupAsync(Signup());

        Assert.Equal(ErrorCodes.DatabaseError, r.ErrorCode);
        Assert.Equal("회원가입 중 오류가 발생했습니다.", r.Message);
    }

    [Fact]
    public async Task ChangeGradeAsync_SaveThrowsEfInvalidOperation_Returns9999AndLogs()
    {
        var userId = SeedUser();
        var ex = new InvalidOperationException("tracking conflict");
        var uow = new FailingSaveUnitOfWork(TestDb.CreateUnitOfWork(_dbName), ex);

        var r = await CreateService(uow).ChangeGradeAsync(userId, "ADMIN");

        Assert.Equal(ErrorCodes.UnknownError, r.ErrorCode);
        Assert.DoesNotContain("tracking conflict", r.Message);
        Assert.Same(ex, _logger.LatestRecord.Exception);
    }

    [Fact]
    public async Task ChangeGradeAsync_UnknownUser_Returns1002()
    {
        var r = await CreateService().ChangeGradeAsync(999, "ADMIN");

        Assert.Equal(ErrorCodes.NotFound, r.ErrorCode);
    }

    [Fact]
    public async Task UpdateUserPassword_Inactive_Returns2004()
    {
        SeedUser(email: "a@test.com", isActive: false);

        var r = await CreateService().UpdateUserPassword("a@test.com", "newpw");

        Assert.Equal(ErrorCodes.InactiveUser, r.ErrorCode);
    }

    [Fact]
    public async Task ChangePasswordAsync_WrongCurrent_Returns2002AndKeepsHash()
    {
        var userId = SeedUser(password: "old");

        var r = await CreateService().ChangePasswordAsync(userId, "wrong", "newpw", null);

        Assert.Equal(ErrorCodes.PasswordMismatch, r.ErrorCode);
        await using var db = TestDb.CreateContext(_dbName);
        Assert.Equal("H:old", (await db.Users.FindAsync(userId))!.PasswordHash);
    }

    [Fact]
    public async Task ChangeEmailAsync_Duplicate_Returns2003()
    {
        SeedUser(loginId: "other", email: "taken@test.com");
        var userId = SeedUser(loginId: "me", email: "me@test.com");

        var r = await CreateService().ChangeEmailAsync(userId, "taken@test.com");

        Assert.Equal(ErrorCodes.DuplicateEmail, r.ErrorCode);
    }

    [Fact]
    public async Task ResetPasswordAsync_UsesConfiguredDefaultPassword()
    {
        var userId = SeedUser(password: "old");

        var r = await CreateService().ResetPasswordAsync(userId);

        Assert.True(r.IsSuccess);
        await using var db = TestDb.CreateContext(_dbName);
        Assert.Equal("H:configured-pw", (await db.Users.FindAsync(userId))!.PasswordHash);
    }

    [Fact]
    public async Task AdminBulkCreateUsersAsync_InvalidPhoneRow_CountsFailAndSavesOthers()
    {
        var models = new[]
        {
            new AdminCreateUserModel { LoginId = "u1", Name = "일", Mobile = "01011112222" },
            new AdminCreateUserModel { LoginId = "u2", Name = "이", Mobile = "123" },
            new AdminCreateUserModel { LoginId = "u3", Name = "삼", Mobile = null },
        };

        var (success, fail) = await CreateService().AdminBulkCreateUsersAsync(models);

        Assert.Equal(2, success);
        Assert.Equal(1, fail);
        await using var db = TestDb.CreateContext(_dbName);
        Assert.Equal(2, await db.Users.CountAsync());
    }
}
