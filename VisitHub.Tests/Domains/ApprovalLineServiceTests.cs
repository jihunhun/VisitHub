using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Testing;
using VisitHub.Domains.ApprovalLines;
using VisitHub.Models;
using VisitHub.Tests.TestSupport;

namespace VisitHub.Tests.Domains;

public class ApprovalLineServiceTests
{
    [Fact]
    public async Task SaveApprovalLinesAsync_SaveFails_Returns9001AndLogs()
    {
        var logger = new FakeLogger<ApprovalLineService>();
        var ex = new DbUpdateException("x");
        var uow = new FailingSaveUnitOfWork(TestDb.CreateUnitOfWork(TestDb.NewName()), ex);

        var r = await new ApprovalLineService(uow, logger)
            .SaveApprovalLinesAsync(new List<ApprovalLineDto> { new() { UserId = 1 } });

        Assert.Equal(ErrorCodes.DatabaseError, r.ErrorCode);
        Assert.Equal("결재라인 수정 중 오류가 발생했습니다.", r.Message);
        Assert.Same(ex, logger.LatestRecord.Exception);
    }
}
