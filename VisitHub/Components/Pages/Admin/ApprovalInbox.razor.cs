using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;
using VisitHub.Components.Shared;
using VisitHub.Domains.Visit;
using VisitHub.Models;
using VisitHub.Services.Mock;

namespace VisitHub.Components.Pages.Admin;

/// <summary>결재 대기함 페이지 code-behind</summary>
public partial class ApprovalInbox
{
    [Inject] private IVisitService VisitService { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthProvider { get; set; } = default!;

    private List<VisitReserveDto> PendingItems { get; set; } = new();
    private const int PageSize = 8;
    private int CurrentPage { get; set; } = 1;
    private int CurrentUserId { get; set; }

    // 승인 다이얼로그
    private bool ShowApproveDialog { get; set; }
    private int ApproveTargetId { get; set; }

    // 거절 다이얼로그
    private bool ShowRejectDialog { get; set; }
    private int RejectTargetId { get; set; }

    private ToastNotification _toast = default!;

    private IEnumerable<VisitReserveDto> PagedItems =>
        PendingItems.Skip((CurrentPage - 1) * PageSize).Take(PageSize);

    protected override async Task OnInitializedAsync()
    {
        var authState = await AuthProvider.GetAuthenticationStateAsync();
        var idClaim = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (int.TryParse(idClaim, out var id))
            CurrentUserId = id;

        await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        PendingItems = await VisitService.GetPendingApprovalsAsync(CurrentUserId);
        CurrentPage = 1;
    }

    private void OpenApproveDialog(int visitId)
    {
        ApproveTargetId = visitId;
        ShowApproveDialog = true;
    }

    private void OpenRejectDialog(int visitId)
    {
        RejectTargetId = visitId;
        ShowRejectDialog = true;
    }

    /// <summary>승인 처리</summary>
    private async Task ConfirmApproveAsync(string? _)
    {
        ShowApproveDialog = false;
        var success = await VisitService.ApproveVisitAsync(ApproveTargetId, CurrentUserId);
        if (success)
        {
            await LoadDataAsync();
            await _toast.ShowAsync("승인 처리되었습니다.", ToastType.Success);
        }
        else
        {
            await _toast.ShowAsync("처리에 실패했습니다.", ToastType.Error);
        }
    }

    /// <summary>거절 처리 (사유 포함)</summary>
    private async Task ConfirmRejectAsync(string? reason)
    {
        ShowRejectDialog = false;
        if (string.IsNullOrWhiteSpace(reason)) return;

        var success = await VisitService.RejectVisitAsync(RejectTargetId, CurrentUserId, reason);
        if (success)
        {
            await LoadDataAsync();
            await _toast.ShowAsync("거절 처리되었습니다.", ToastType.Info);
        }
        else
        {
            await _toast.ShowAsync("처리에 실패했습니다.", ToastType.Error);
        }
    }
}
