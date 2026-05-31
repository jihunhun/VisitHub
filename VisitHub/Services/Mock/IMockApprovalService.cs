using VisitHub.Models;

namespace VisitHub.Services.Mock;

/// <summary>결재라인 관리 Mock 서비스 인터페이스 (SYSTEM_ADMIN 전용)</summary>
public interface IMockApprovalService
{
    /// <summary>현재 결재라인 목록 조회</summary>
    Task<List<ApprovalLineDto>> GetApprovalLinesAsync();

    /// <summary>결재라인 전체 저장 (기존 삭제 후 새 순서로 재삽입)</summary>
    Task<bool> SaveApprovalLinesAsync(List<ApprovalLineDto> lines);

    /// <summary>진행 중인 신청 수 조회 (결재라인 변경 시 안내용)</summary>
    Task<int> GetPendingVisitCountAsync();
}
