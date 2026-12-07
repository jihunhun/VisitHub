using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using VisitHub.Infrastructure.Helpers;

namespace VisitHub.Tests.Helpers;

public class ServiceFailureTests
{
    [Fact]
    public void FromException_DbUpdateException_Returns9001AndLogsOriginal()
    {
        var logger = new FakeLogger();
        var ex = new DbUpdateException("FK violation");

        var r = ServiceFailure.FromException(logger, ex, "회원가입");

        Assert.Equal("9001", r.ErrorCode);
        Assert.Equal("회원가입 중 오류가 발생했습니다.", r.Message);
        Assert.Same(ex, logger.LatestRecord.Exception);
        Assert.Equal(LogLevel.Error, logger.LatestRecord.Level);
    }

    [Fact]
    public void FromException_EfInvalidOperation_Returns9999AndHidesTechnicalMessage()
    {
        var logger = new FakeLogger();
        var ex = new InvalidOperationException("A second operation was started on this context instance");

        var r = ServiceFailure.FromException<int>(logger, ex, "방문 신청");

        Assert.Equal("9999", r.ErrorCode);
        Assert.Equal("방문 신청 중 알 수 없는 오류가 발생했습니다.", r.Message);
        Assert.DoesNotContain("second operation", r.Message);
        Assert.Same(ex, logger.LatestRecord.Exception);
    }
}
