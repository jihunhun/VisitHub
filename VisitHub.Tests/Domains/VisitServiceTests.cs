using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Testing;
using VisitHub.Domains.Visit;
using VisitHub.Infrastructure.Data.Entities;
using VisitHub.Infrastructure.Data.UnitOfWork;
using VisitHub.Models;
using VisitHub.Tests.TestSupport;

namespace VisitHub.Tests.Domains;

public class VisitServiceTests
{
    private readonly string _dbName = TestDb.NewName();
    private readonly FakeLogger<VisitService> _logger = new();

    private VisitService CreateService(IUnitOfWork? uow = null)
        => new(uow ?? TestDb.CreateUnitOfWork(_dbName), _logger);

    private static VisitApplyModel Apply(DateTime start) => new()
    {
        Purpose = "미팅",
        VisitLocation = "본관",
        StartVisitDate = start,
        EndVisitDate = start.AddHours(1),
        Visitors = { },
    };

    private static VisitApplyModel ApplyWithVisitor(DateTime start)
    {
        var model = Apply(start);
        model.Visitors = new List<VisitorInputModel>
        {
            new() { Name = "방문자", Email = "guest@test.com", Mobile = "01012345678", VisitorTypeId = 1 }
        };
        return model;
    }

    private int SeedVisit(string statusCode, int currentStep = 0)
    {
        using var db = TestDb.CreateContext(_dbName);
        var visit = new VisitReserve
        {
            StatusCode = statusCode,
            StartVisitDate = DateTime.Now.AddDays(1),
            EndVisitDate = DateTime.Now.AddDays(1).AddHours(1),
            CurrentApprovalStep = currentStep,
            RequiredApprovalCount = currentStep,
            GuestName = "방문자",
            GuestEmail = "guest@test.com",
            InsertDate = DateTime.UtcNow,
        };
        db.VisitReserves.Add(visit);
        db.SaveChanges();
        return visit.VisitReserveId;
    }

    [Fact]
    public async Task CreateVisitAsync_PastStartDate_Returns1001AndSavesNothing()
    {
        var r = await CreateService().CreateVisitAsync(ApplyWithVisitor(DateTime.Now.AddHours(-1)), null, "PENDING");

        Assert.Equal(ErrorCodes.InvalidInput, r.ErrorCode);
        Assert.Equal("방문 시작 일시는 현재 이후로 선택해주세요.", r.Message);
        await using var db = TestDb.CreateContext(_dbName);
        Assert.Equal(0, await db.VisitReserves.CountAsync());
        Assert.Equal(0, await db.Visitors.CountAsync());
    }

    [Fact]
    public async Task CreateVisitAsync_DraftWithPastDate_Succeeds()
    {
        var r = await CreateService().CreateVisitAsync(ApplyWithVisitor(DateTime.Now.AddHours(-1)), null, "DRAFT");

        Assert.True(r.IsSuccess);
        Assert.True(r.Data > 0);
    }

    [Fact]
    public async Task CreateVisitAsync_SaveFails_Returns9001()
    {
        var uow = new FailingSaveUnitOfWork(TestDb.CreateUnitOfWork(_dbName), new DbUpdateException("x"));

        var r = await CreateService(uow).CreateVisitAsync(ApplyWithVisitor(DateTime.Now.AddDays(1)), null, "PENDING");

        Assert.Equal(ErrorCodes.DatabaseError, r.ErrorCode);
        Assert.Equal("방문 신청 중 오류가 발생했습니다.", r.Message);
    }

    [Fact]
    public async Task UpdateVisitAsync_NotDraft_Returns1003()
    {
        var id = SeedVisit("PENDING", currentStep: 1);

        var r = await CreateService().UpdateVisitAsync(id, ApplyWithVisitor(DateTime.Now.AddDays(1)), "PENDING");

        Assert.Equal(ErrorCodes.InvalidState, r.ErrorCode);
    }

    [Fact]
    public async Task CancelVisitAsync_Approved_Returns1003()
    {
        var id = SeedVisit("APPROVED");

        var r = await CreateService().CancelVisitAsync(id);

        Assert.Equal(ErrorCodes.InvalidState, r.ErrorCode);
        Assert.Equal("취소할 수 없는 신청입니다.", r.Message);
    }

    [Fact]
    public async Task ApproveVisitAsync_NotCurrentApprover_Returns1003AndKeepsPending()
    {
        var id = SeedVisit("PENDING", currentStep: 1);
        await using (var db = TestDb.CreateContext(_dbName))
        {
            db.VisitApprovals.Add(new VisitApproval
            {
                VisitReserveId = id, StepOrder = 1, ApproverUserId = 10, DecisionCode = "PENDING"
            });
            await db.SaveChangesAsync();
        }

        var r = await CreateService().ApproveVisitAsync(id, approverUserId: 99);

        Assert.Equal(ErrorCodes.InvalidState, r.ErrorCode);
        await using var check = TestDb.CreateContext(_dbName);
        Assert.Equal("PENDING", (await check.VisitApprovals.SingleAsync()).DecisionCode);
    }
}
