using VisitHub.Models;

namespace VisitHub.Domains.ApprovalLines;

public interface IApprovalLineService
{
    /// <summary>결재라인 조회</summary>
    Task<List<ApprovalLineDto>> GetApprovalLinesAsync();

    /// <summary>결재라인 수정</summary>
    Task<ApiResponse> SaveApprovalLinesAsync(List<ApprovalLineDto> lines);

    /// <summary>결재대기 개수</summary>
    Task<int> GetPendingVisitCountAsync();
}