using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;
using VisitHub.Components.Shared;
using VisitHub.Domains.Visit;
using VisitHub.Models;

namespace VisitHub.Components.Pages.My;

/// <summary>내 신청 조회 페이지 code-behind</summary>
public partial class MyVisits
{
    [Inject] private IVisitService VisitService { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthProvider { get; set; } = default!;

    // 전체 목록 (DRAFT 제외)
    private List<VisitReserveDto> AllVisits { get; set; } = new();
    // 임시저장 목록
    private List<VisitReserveDto> DraftVisits { get; set; } = new();

    private const int PageSize = 8;
    private int AllCurrentPage { get; set; } = 1;
    private int DraftCurrentPage { get; set; } = 1;

    // 현재 탭 (all / draft)
    private string ActiveTab { get; set; } = "all";

    // 취소 확인 다이얼로그
    private bool ShowCancelDialog { get; set; }
    private int CancelTargetId { get; set; }
    private ToastNotification _toast = default!;

    /// <summary>현재 페이지에 해당하는 전체 목록</summary>
    private IEnumerable<VisitReserveDto> PagedAllVisits =>
        AllVisits.Skip((AllCurrentPage - 1) * PageSize).Take(PageSize);

    /// <summary>현재 페이지에 해당하는 임시저장 목록</summary>
    private IEnumerable<VisitReserveDto> PagedDraftVisits =>
        DraftVisits.Skip((DraftCurrentPage - 1) * PageSize).Take(PageSize);

    protected override async Task OnInitializedAsync()
    {
        await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        var userId = await GetCurrentUserIdAsync();
        if (userId == null) return;

        var all = await VisitService.GetMyVisitsAsync(userId.Value);

        // DRAFT와 그 외 분리
        DraftVisits = all.Where(v => v.StatusCode == "DRAFT").ToList();
        AllVisits = all.Where(v => v.StatusCode != "DRAFT").ToList();
    }

    private void SetTab(string tab)
    {
        ActiveTab = tab;
        AllCurrentPage = 1;
        DraftCurrentPage = 1;
    }

    /// <summary>탭 버튼 CSS 클래스 반환</summary>
    private string TabClass(string tab) => tab == ActiveTab
        ? "text-blue-600 border-blue-600"
        : "text-slate-500 border-transparent hover:text-slate-700";

    private void OpenCancelDialog(int visitId)
    {
        CancelTargetId = visitId;
        ShowCancelDialog = true;
    }

    private async Task ConfirmCancelAsync(string? _)
    {
        ShowCancelDialog = false;

        try
        {
            var result = await VisitService.CancelVisitAsync(CancelTargetId);
            await LoadDataAsync();

            if (result.IsSuccess)
                await _toast.ShowAsync("신청이 취소되었습니다.", ToastType.Success);
            else
                await _toast.ShowAsync(result.Message, ToastType.Error);
        }
        catch (Exception)
        {
            await _toast.ShowAsync("처리 중 오류가 발생했습니다. 잠시 후 다시 시도해주세요.", ToastType.Error);
        }
    }

    private async Task<int?> GetCurrentUserIdAsync()
    {
        var authState = await AuthProvider.GetAuthenticationStateAsync();
        var idClaim = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(idClaim, out var id) ? id : null;
    }
}
