using VisitHub.Models;

namespace VisitHub.Services.Mock;

/// <summary>
/// 방문 신청 Mock 서비스.
/// MockDatabase의 정적 컬렉션을 읽고 수정한다.
/// </summary>
public class MockVisitService : IMockVisitService
{
    private static List<VisitReserveDto> Visits => MockDatabase.VisitReserves;

    public Task<List<VisitReserveDto>> GetAllVisitsAsync(string? statusFilter = null, string? keyword = null)
    {
        var query = Visits.AsEnumerable();

        // 상태 필터
        if (!string.IsNullOrEmpty(statusFilter) && statusFilter != "ALL")
            query = query.Where(v => v.StatusCode == statusFilter);

        // 키워드 검색: 신청자명, 방문목적, 방문장소, 이메일 대상
        if (!string.IsNullOrEmpty(keyword))
        {
            query = query.Where(v =>
                (v.ApplicantName?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (v.GuestName?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (v.Purpose?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (v.VisitLocation?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (v.GuestEmail?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var result = query.OrderByDescending(v => v.InsertDate).ToList();
        return Task.FromResult(result);
    }

    public Task<List<VisitReserveDto>> GetMyVisitsAsync(int userId)
    {
        var result = Visits
            .Where(v => v.ApplicantUserId == userId)
            .OrderByDescending(v => v.InsertDate)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<List<VisitReserveDto>> GetPendingApprovalsAsync(int approverUserId)
    {
        // 현재 사용자가 승인자이고, 현재 결재 단계에 해당하는 PENDING 항목만 반환
        var result = Visits
            .Where(v => v.StatusCode == "PENDING" &&
                        v.Approvals.Any(a =>
                            a.ApproverUserId == approverUserId &&
                            a.StepOrder == v.CurrentApprovalStep &&
                            a.DecisionCode == "PENDING"))
            .OrderByDescending(v => v.InsertDate)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<VisitReserveDto?> GetVisitDetailAsync(int visitReserveId)
    {
        var result = Visits.FirstOrDefault(v => v.VisitReserveId == visitReserveId);
        return Task.FromResult(result);
    }

    public Task<List<VisitReserveDto>> GetGuestVisitsByEmailAsync(string guestEmail)
    {
        var result = Visits
            .Where(v => v.GuestEmail?.Equals(guestEmail, StringComparison.OrdinalIgnoreCase) ?? false)
            .OrderByDescending(v => v.InsertDate)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<int> CreateVisitAsync(VisitApplyModel model, int? applicantUserId, string statusCode)
    {
        var newId = Visits.Any() ? Visits.Max(v => v.VisitReserveId) + 1 : 1;

        // 결재라인 존재 여부에 따라 Status 결정
        var approvalLines = MockDatabase.ApprovalLines.Where(a => a.IsActive).OrderBy(a => a.StepOrder).ToList();
        // DRAFT 저장 요청이면 그대로 DRAFT, 나머지(PENDING 요청)는 결재라인 유무에 따라 결정
        var finalStatus = statusCode == "DRAFT"
            ? "DRAFT"
            : (approvalLines.Any() ? "PENDING" : "APPROVED");

        var newVisit = new VisitReserveDto
        {
            VisitReserveId = newId,
            ApplicantUserId = applicantUserId,
            ApplicantName = applicantUserId.HasValue
                ? MockDatabase.Users.FirstOrDefault(u => u.UserId == applicantUserId)?.Name
                : model.Visitors.FirstOrDefault()?.Name,
            Purpose = model.Purpose,
            VisitLocation = model.VisitLocation,
            StartVisitDate = model.StartVisitDate!.Value,
            EndVisitDate = model.EndVisitDate!.Value,
            StatusCode = finalStatus,
            CurrentApprovalStep = finalStatus == "PENDING" ? 1 : 0,
            RequiredApprovalCount = approvalLines.Count,
            InsertDate = DateTime.Now,
            Visitors = model.Visitors.Select((v, i) => new VisitorDto
            {
                VisitorId = i + 1,
                Name = v.Name,
                Email = v.Email,
                Mobile = v.Mobile,
                VisitorTypeName = MockDatabase.VisitorTypes.FirstOrDefault(t => t.VisitorTypeId == v.VisitorTypeId)?.TypeName ?? "일반방문",
                IsPrimary = i == 0
            }).ToList(),
            Approvals = finalStatus == "PENDING"
                ? approvalLines.Select(al => new ApprovalStepDto
                {
                    VisitApprovalId = 100 + newId + al.StepOrder,
                    VisitReserveId = newId,
                    StepOrder = al.StepOrder,
                    ApproverUserId = al.UserId,
                    ApproverName = al.UserName,
                    DecisionCode = "PENDING"
                }).ToList()
                : new List<ApprovalStepDto>()
        };

        Visits.Add(newVisit);
        return Task.FromResult(newId);
    }

    public Task<bool> UpdateVisitAsync(int reserveId, VisitApplyModel model, string statusCode)
    {
        var visit = Visits.FirstOrDefault(v => v.VisitReserveId == reserveId);
        if (visit == null) return Task.FromResult(false);

        visit.Purpose = model.Purpose;
        visit.VisitLocation = model.VisitLocation;
        visit.StartVisitDate = model.StartVisitDate!.Value;
        visit.EndVisitDate = model.EndVisitDate!.Value;
        visit.StatusCode = statusCode;

        return Task.FromResult(true);
    }

    public Task<bool> CancelVisitAsync(int visitReserveId)
    {
        var visit = Visits.FirstOrDefault(v => v.VisitReserveId == visitReserveId);
        if (visit == null || visit.StatusCode is not ("DRAFT" or "PENDING"))
            return Task.FromResult(false);

        visit.StatusCode = "CANCELLED";
        return Task.FromResult(true);
    }

    public Task<bool> ApproveVisitAsync(int visitReserveId, int approverUserId, string? comment = null)
    {
        var visit = Visits.FirstOrDefault(v => v.VisitReserveId == visitReserveId);
        if (visit == null) return Task.FromResult(false);

        // 현재 단계의 결재 항목 업데이트
        var approval = visit.Approvals.FirstOrDefault(a =>
            a.ApproverUserId == approverUserId && a.StepOrder == visit.CurrentApprovalStep);
        if (approval == null) return Task.FromResult(false);

        approval.DecisionCode = "APPROVED";
        approval.DecidedAt = DateTime.Now;
        approval.Comment = comment;

        // 다음 단계 여부 확인
        var nextStep = visit.CurrentApprovalStep + 1;
        var hasNextStep = visit.Approvals.Any(a => a.StepOrder == nextStep);

        if (hasNextStep)
        {
            visit.CurrentApprovalStep = nextStep;
            // StatusCode는 PENDING 유지
        }
        else
        {
            // 모든 결재 완료
            visit.StatusCode = "APPROVED";
            visit.ApprovedAt = DateTime.Now;
        }

        return Task.FromResult(true);
    }

    public Task<bool> RejectVisitAsync(int visitReserveId, int approverUserId, string rejectReason)
    {
        var visit = Visits.FirstOrDefault(v => v.VisitReserveId == visitReserveId);
        if (visit == null) return Task.FromResult(false);

        var approval = visit.Approvals.FirstOrDefault(a =>
            a.ApproverUserId == approverUserId && a.StepOrder == visit.CurrentApprovalStep);
        if (approval == null) return Task.FromResult(false);

        approval.DecisionCode = "REJECTED";
        approval.DecidedAt = DateTime.Now;
        approval.Comment = rejectReason;

        visit.StatusCode = "REJECTED";
        visit.RejectedAt = DateTime.Now;
        visit.RejectReason = rejectReason;

        return Task.FromResult(true);
    }

    public Task<bool> DeleteVisitAsync(int visitReserveId)
    {
        var visit = Visits.FirstOrDefault(v => v.VisitReserveId == visitReserveId);
        if (visit == null || visit.StatusCode != "REJECTED")
            return Task.FromResult(false);

        Visits.Remove(visit);
        return Task.FromResult(true);
    }

    public Task<List<VisitorTypeDto>> GetVisitorTypesAsync()
    {
        return Task.FromResult(MockDatabase.VisitorTypes);
    }
}
