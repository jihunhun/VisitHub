using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using VisitHub.Domains.Email;
using VisitHub.Models;
using VisitHub.Tests.TestSupport;

namespace VisitHub.Tests.Domains;

public class EmailServiceTests
{
    private readonly string _dbName = TestDb.NewName();
    private readonly FakeLogger<EmailService> _logger = new();

    private EmailService CreateService()
        => new(ThrowingResend.Create(), TestDb.CreateUnitOfWork(_dbName), new FakeHashProvider(),
            new ConfigurationBuilder().Build(), _logger,
            Options.Create(new EmailOptions { FromAddress = "VisitHub <test@example.com>" }));

    [Fact]
    public async Task SendCodeAsync_ResendThrows_Returns5001AndRecordsFailedOutbox()
    {
        var r = await CreateService().SendCodeAsync("a@test.com", EmailPurposeCode.Signup);

        Assert.Equal(ErrorCodes.EmailSendFailed, r.ErrorCode);
        Assert.Equal("인증번호 전송 중 오류가 발생했습니다.", r.Message);
        await using var db = TestDb.CreateContext(_dbName);
        Assert.Equal("FAILED", (await db.EmailOutboxes.SingleAsync()).StatusCode);
        Assert.Contains(_logger.Collector.GetSnapshot(), x => x.Level == LogLevel.Error);
    }

    [Fact]
    public async Task CreateVerificationCodeAsync_ReturnsSixDigitCode()
    {
        var r = await CreateService().CreateVerificationCodeAsync("a@test.com", EmailPurposeCode.Signup, null, null);

        Assert.True(r.IsSuccess);
        Assert.Equal(6, r.Data!.Length);
        Assert.True(r.Data.All(char.IsAsciiDigit));
    }
}
