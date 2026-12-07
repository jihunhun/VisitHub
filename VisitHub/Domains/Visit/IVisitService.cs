using VisitHub.Models;

namespace VisitHub.Domains.Visit;

public interface IVisitService
{
    /// <summary>모든 방문신청 조회</summary>
    Task<List<VisitReserveDto>> GetAllVisitsAsync(string? statusFilter = null, string? keyword = null);
    
    /// <summary>방문 유형 조회</summary>
    Task<List<VisitorTypeDto>> GetVisitorTypesAsync();

    /// <summary>방문신청 정보 조회</summary>
    Task<VisitReserveDto?> GetVisitDetailAsync(int visitReserveId);

    /// <summary>내 방문신청 조회</summary>
    Task<List<VisitReserveDto>> GetMyVisitsAsync(int userId);

    /// <summary>비회원 방문신청 조회 (인증된 이메일 기준)</summary>
    Task<List<VisitReserveDto>> GetGuestVisitsAsync(string guestEmail);

    /// <summary>방문 신청 생성 (DRAFT 또는 PENDING/APPROVED)</summary>
    Task<ApiResponse<int>> CreateVisitAsync(VisitApplyModel model, int? applicantUserId, string statusCode);

    /// <summary>기존 방문 신청 수정 (DRAFT → DRAFT 또는 DRAFT → PENDING)</summary>
    Task<ApiResponse> UpdateVisitAsync(int visitReserveId, VisitApplyModel model, string statusCode);

    /// <summary>방문신청 취소</summary>
    Task<ApiResponse> CancelVisitAsync(int visitReserveId);

    /// <summary>방문신청 삭제</summary>
    Task<ApiResponse> DeleteVisitAsync(int visitReserveId);

    /// <summary>해당 유저의 방문신청 결재건 조회</summary>
    Task<List<VisitReserveDto>> GetPendingApprovalsAsync(int approverUserId);

    /// <summary>방문신청 승인</summary>
    Task<ApiResponse> ApproveVisitAsync(int visitReserveId, int approverUserId, string? comment = null);

    /// <summary>방문신청 결재 반려</summary>
    Task<ApiResponse> RejectVisitAsync(int visitReserveId, int approverUserId, string rejectReason);
}