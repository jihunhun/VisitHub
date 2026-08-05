using Microsoft.AspNetCore.Components;
using VisitHub.Components.Shared;
using VisitHub.Domains.ApprovalLines;
using VisitHub.Domains.Users;
using VisitHub.Models;
using VisitHub.Services.Mock;

namespace VisitHub.Components.Pages.SystemAdmin;

/// <summary>결재라인 관리 페이지 code-behind (SYSTEM_ADMIN 전용)</summary>
public partial class ApprovalLineManage
{
    [Inject] private IApprovalLineService ApprovalService { get; set; } = default!;
    [Inject] private IUserService UserService { get; set; } = default!;

    // 관리자 후보 목록 (ADMIN 이상 활성 사용자)
    private List<UserDto> AdminCandidates { get; set; } = new();
    // 현재 편집 중인 결재라인
    private List<ApprovalLineDto> CurrentLines { get; set; } = new();

    private string CandidateFilter { get; set; } = string.Empty;
    private int PendingCount { get; set; }

    // 저장 확인 다이얼로그
    private bool ShowSaveDialog { get; set; }

    private ToastNotification _toast = default!;

    /// <summary>후보 검색 필터 적용 결과</summary>
    private IEnumerable<UserDto> FilteredCandidates =>
        string.IsNullOrWhiteSpace(CandidateFilter)
            ? AdminCandidates
            : AdminCandidates.Where(u =>
                u.Name.Contains(CandidateFilter) ||
                u.LoginId.Contains(CandidateFilter));

    protected override async Task OnInitializedAsync()
    {
        AdminCandidates = await UserService.GetAllUsersAsync(null, true);

        var lines = await ApprovalService.GetApprovalLinesAsync();
        // 현재 라인의 사용자 정보를 AdminCandidates에서 보완
        CurrentLines = lines.Select(l =>
        {
            // 유저 리스트에서 결재라인에 포함된 유저 찾기
            var user = AdminCandidates.FirstOrDefault(u => u.UserId == l.UserId);
            return new ApprovalLineDto
            {
                ApprovalLineId = l.ApprovalLineId,
                StepOrder = l.StepOrder,
                UserId = l.UserId,
                UserName = user?.Name ?? l.UserName,
                UserLoginId = user?.LoginId ?? l.UserLoginId,
                UserEmail = user?.Email ?? l.UserEmail,
                GradeCode = user?.GradeCode ?? l.GradeCode,
                IsActive = l.IsActive
            };
        }).ToList();
    }

    /// <summary>관리자 클릭 시 결재라인에 추가 (중복 방지)</summary>
    private void AddToLine(UserDto user)
    {
        if (CurrentLines.Any(l => l.UserId == user.UserId)) return;

        CurrentLines.Add(new ApprovalLineDto
        {
            StepOrder = CurrentLines.Count + 1,
            UserId = user.UserId,
            UserName = user.Name,
            UserLoginId = user.LoginId,
            UserEmail = user.Email,
            GradeCode = user.GradeCode,
            IsActive = true
        });
    }

    /// <summary>결재라인에서 제거</summary>
    private void RemoveFromLine(int index)
    {
        CurrentLines.RemoveAt(index);
    }

    /// <summary>순서 위로 이동 (swap)</summary>
    private void MoveUp(int index)
    {
        if (index <= 0) return;
        (CurrentLines[index - 1], CurrentLines[index]) = (CurrentLines[index], CurrentLines[index - 1]);
    }

    /// <summary>순서 아래로 이동 (swap)</summary>
    private void MoveDown(int index)
    {
        if (index >= CurrentLines.Count - 1) return;
        (CurrentLines[index], CurrentLines[index + 1]) = (CurrentLines[index + 1], CurrentLines[index]);
    }

    /// <summary>저장 버튼 클릭: 진행 중 신청 수 조회 후 확인 모달 표시</summary>
    private async Task OpenSaveDialog()
    {
        PendingCount = await ApprovalService.GetPendingVisitCountAsync();
        ShowSaveDialog = true;
    }

    /// <summary>확인 모달에서 저장 확인 시 처리</summary>
    private async Task ConfirmSaveAsync(string? _)
    {
        ShowSaveDialog = false;

        var success = await ApprovalService.SaveApprovalLinesAsync(CurrentLines);
        if (success)
        {
            // 저장 후 다시 로드 (StepOrder 재정렬 반영)
            var saved = await ApprovalService.GetApprovalLinesAsync();
            CurrentLines = saved;
            await _toast.ShowAsync("결재라인이 저장되었습니다.", ToastType.Success);
        }
        else
        {
            await _toast.ShowAsync("저장에 실패했습니다.", ToastType.Error);
        }
    }
}
