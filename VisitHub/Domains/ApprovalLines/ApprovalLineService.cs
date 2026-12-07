using Microsoft.EntityFrameworkCore;
using VisitHub.Infrastructure.Data.Entities;
using VisitHub.Infrastructure.Data.UnitOfWork;
using VisitHub.Infrastructure.Helpers;
using VisitHub.Models;

namespace VisitHub.Domains.ApprovalLines;

public class ApprovalLineService : IApprovalLineService
{
    private readonly IUnitOfWork _db;
    private readonly ILogger<ApprovalLineService> _logger;

    public ApprovalLineService(IUnitOfWork db, ILogger<ApprovalLineService> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <summary>
    /// 결재라인 조회
    /// </summary>
    /// <returns></returns>
    public async Task<List<ApprovalLineDto>> GetApprovalLinesAsync()
    {
        var lines = await _db.ApprovalLines.Query()
            .OrderBy(l => l.StepOrder).ToListAsync();

        return lines.Select(ToApprovalLineDto).ToList();
    }

    /// <summary>
    /// 결재라인 수정
    /// </summary>
    /// <param name="lines"></param>
    /// <returns></returns>
    public async Task<ApiResponse> SaveApprovalLinesAsync(List<ApprovalLineDto> lines)
    {
        try
        {
            // 1. 기존 전체 삭제
            var existing = await _db.ApprovalLines.Query().ToListAsync();
            foreach (var line in existing)
                _db.ApprovalLines.Delete(line);

            // 2. 새 순서로 재삽입
            for (int i = 0; i < lines.Count; i++)
            {
                await _db.ApprovalLines.AddAsync(new ApprovalLine
                {
                    StepOrder = i + 1,
                    UserId = lines[i].UserId,
                    IsActive = true,
                    InsertDate = DateTime.UtcNow,
                });
            }
            // 3. 한 번에 커밋 (삭제 + 삽입이 하나의 트랜잭션으로 처리)
            await _db.SaveChangesAsync();
            return ApiResponse.Success();
        }
        catch (Exception ex)
        {
            return ServiceFailure.FromException(_logger, ex, "결재라인 수정");
        }
    }

    /// <summary>
    /// 결재대기 개수
    /// </summary>
    /// <returns></returns>
    public async Task<int> GetPendingVisitCountAsync()
    {
        var visitCount = await _db.VisitReserve.Query()
            .Where(v => v.StatusCode == "PENDING")
            .CountAsync();

        return visitCount;
    }


    private static ApprovalLineDto ToApprovalLineDto(ApprovalLine l) => new()
    {
        ApprovalLineId = l.ApprovalLineId,
        StepOrder = l.StepOrder,
        UserId = l.UserId,
        IsActive = l.IsActive,
    };
}