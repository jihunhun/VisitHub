using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using VisitHub.Components.Shared;
using VisitHub.Domains.Visit;
using VisitHub.Models;

namespace VisitHub.Components.Pages.Admin;

/// <summary>방문 신청 목록 페이지 code-behind (ADMIN 이상)</summary>
public partial class VisitList
{
    [Inject] private IVisitService VisitService { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthProvider { get; set; } = default!;

    // 필터 상태
    private string StatusFilter { get; set; } = "ALL";
    private string Keyword { get; set; } = string.Empty;

    // 데이터
    private List<VisitReserveDto> AllItems { get; set; } = new();
    private const int PageSize = 8;
    private int CurrentPage { get; set; } = 1;

    // 권한
    private bool IsSystemAdmin { get; set; }

    // 삭제 다이얼로그
    private bool ShowDeleteDialog { get; set; }
    private int DeleteTargetId { get; set; }
    private ToastNotification _toast = default!;

    /// <summary>현재 페이지에 해당하는 아이템 목록</summary>
    private IEnumerable<VisitReserveDto> PagedItems =>
        AllItems.Skip((CurrentPage - 1) * PageSize).Take(PageSize);

    protected override async Task OnInitializedAsync()
    {
        var authState = await AuthProvider.GetAuthenticationStateAsync();
        IsSystemAdmin = authState.User.IsInRole("SYSTEM_ADMIN");

        await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        AllItems = await VisitService.GetAllVisitsAsync(
            StatusFilter == "ALL" ? null : StatusFilter,
            string.IsNullOrWhiteSpace(Keyword) ? null : Keyword);
        CurrentPage = 1;
    }

    private async Task HandleSearchAsync() => await LoadDataAsync();

    private async Task HandleResetAsync()
    {
        StatusFilter = "ALL";
        Keyword = string.Empty;
        await LoadDataAsync();
    }

    /// <summary>Enter 키 입력 시 검색 실행</summary>
    private async Task HandleKeydown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter")
            await HandleSearchAsync();
    }

    private void OpenDeleteDialog(int visitId)
    {
        DeleteTargetId = visitId;
        ShowDeleteDialog = true;
    }

    private async Task ConfirmDeleteAsync(string? _)
    {
        ShowDeleteDialog = false;

        try
        {
            var result = await VisitService.DeleteVisitAsync(DeleteTargetId);
            if (result.IsSuccess)
            {
                await LoadDataAsync();
                await _toast.ShowAsync("삭제되었습니다.", ToastType.Success);
            }
            else
            {
                await _toast.ShowAsync(result.Message, ToastType.Error);
            }
        }
        catch (Exception)
        {
            await _toast.ShowAsync("처리 중 오류가 발생했습니다. 잠시 후 다시 시도해주세요.", ToastType.Error);
        }
    }
}
