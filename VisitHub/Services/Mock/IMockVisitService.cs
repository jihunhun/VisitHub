using VisitHub.Models;

namespace VisitHub.Services.Mock;

/// <summary>방문 신청 관련 Mock 서비스 인터페이스</summary>
public interface IMockVisitService
{
    /// <summary>전체 방문 신청 목록 (ADMIN용)</summary>
    Task<List<VisitReserveDto>> GetAllVisitsAsync(string? statusFilter = null, string? keyword = null);

    /// <summary>특정 사용자의 방문 신청 목록</summary>
    Task<List<VisitReserveDto>> GetMyVisitsAsync(int userId);

    /// <summary>내 결재 대기 목록 (현재 사용자가 승인자인 PENDING 항목)</summary>
    Task<List<VisitReserveDto>> GetPendingApprovalsAsync(int approverUserId);

    /// <summary>방문 신청 상세 조회</summary>
    Task<VisitReserveDto?> GetVisitDetailAsync(int visitReserveId);

    /// <summary>비회원 신청 이메일로 조회</summary>
    Task<List<VisitReserveDto>> GetGuestVisitsByEmailAsync(string guestEmail);

    /// <summary>방문 신청 생성 (DRAFT 또는 PENDING)</summary>
    Task<int> CreateVisitAsync(VisitApplyModel model, int? applicantUserId, string statusCode);

    /// <summary>방문 신청 수정 (DRAFT 이어서 작성)</summary>
    Task<bool> UpdateVisitAsync(int reserveId, VisitApplyModel model, string statusCode);

    /// <summary>방문 신청 취소 (DRAFT/PENDING만 가능)</summary>
    Task<bool> CancelVisitAsync(int visitReserveId);

    /// <summary>결재 승인 처리</summary>
    Task<bool> ApproveVisitAsync(int visitReserveId, int approverUserId, string? comment = null);

    /// <summary>결재 거절 처리</summary>
    Task<bool> RejectVisitAsync(int visitReserveId, int approverUserId, string rejectReason);

    /// <summary>방문 신청 삭제 (SYSTEM_ADMIN, REJECTED만 가능)</summary>
    Task<bool> DeleteVisitAsync(int visitReserveId);

    /// <summary>방문자 유형 목록 조회</summary>
    Task<List<VisitorTypeDto>> GetVisitorTypesAsync();
}
