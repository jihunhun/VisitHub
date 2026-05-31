using VisitHub.Models;

namespace VisitHub.Services.Mock;

/// <summary>결재라인 관리 Mock 서비스 구현체</summary>
public class MockApprovalService : IMockApprovalService
{
    private static List<ApprovalLineDto> Lines => MockDatabase.ApprovalLines;

    public Task<List<ApprovalLineDto>> GetApprovalLinesAsync()
    {
        var result = Lines.OrderBy(l => l.StepOrder).ToList();
        return Task.FromResult(result);
    }

    public Task<bool> SaveApprovalLinesAsync(List<ApprovalLineDto> lines)
    {
        Lines.Clear();

        // StepOrder UNIQUE 제약을 고려해 순서대로 재삽입
        for (int i = 0; i < lines.Count; i++)
        {
            Lines.Add(new ApprovalLineDto
            {
                ApprovalLineId = i + 1,
                StepOrder = i + 1,
                UserId = lines[i].UserId,
                UserName = lines[i].UserName,
                UserLoginId = lines[i].UserLoginId,
                UserEmail = lines[i].UserEmail,
                GradeCode = lines[i].GradeCode,
                IsActive = true
            });
        }

        return Task.FromResult(true);
    }

    public Task<int> GetPendingVisitCountAsync()
    {
        var count = MockDatabase.VisitReserves.Count(v => v.StatusCode == "PENDING");
        return Task.FromResult(count);
    }
}
