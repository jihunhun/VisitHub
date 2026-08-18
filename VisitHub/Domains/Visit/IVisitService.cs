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

    /// <summary>방문 신청 생성 (DRAFT 또는 PENDING/APPROVED)</summary>
    Task<int> CreateVisitAsync(VisitApplyModel model, int? applicantUserId, string statusCode);

    /// <summary>기존 방문 신청 수정 (DRAFT → DRAFT 또는 DRAFT → PENDING)</summary>
    Task UpdateVisitAsync(int visitReserveId, VisitApplyModel model, string statusCode);

    /// <summary>방문신청 취소</summary>
    Task<bool> CancelVisitAsync(int visitReserveId);

    /// <summary>방문신청 삭제</summary>
    Task<bool> DeleteVisitAsync(int visitReserveId);
}