using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using VisitHub.Auth;
using VisitHub.Components.Shared;
using VisitHub.Domains.Visit;
using VisitHub.Models;

namespace VisitHub.Components.Pages.Visit;

/// <summary>
/// 방문 신청 상세 페이지 code-behind.
/// 관리자, 신청자 본인(회원), 이메일 인증을 마친 비회원 본인만 조회할 수 있다.
/// </summary>
public partial class VisitDetail
{
    [Inject] private IVisitService VisitService { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthProvider { get; set; } = default!;
    [Inject] private GuestAccessState GuestAccess { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    /// <summary>URL 경로 파라미터 (/visits/{VisitReserveId})</summary>
    [Parameter]
    public int VisitReserveId { get; set; }

    private VisitReserveDto? Visit { get; set; }
    private string? ErrorMessage { get; set; }
    private bool IsGuestViewer { get; set; }
    private bool ShowCancelDialog { get; set; }
    private ToastNotification _toast = default!;

    /// <summary>비회원 본인이고 결재 진행 중(PENDING)인 신청만 취소 버튼 표시</summary>
    private bool CanGuestCancel =>
        IsGuestViewer
        && Visit is { StatusCode: "PENDING", ApplicantUserId: null }
        && GuestAccess.CanAccess(Visit.GuestEmail);

    protected override async Task OnInitializedAsync()
    {
        var authState = await AuthProvider.GetAuthenticationStateAsync();
        var user = authState.User;
        IsGuestViewer = user.Identity?.IsAuthenticated != true;

        var visit = await VisitService.GetVisitDetailAsync(VisitReserveId);
        if (visit == null)
        {
            ErrorMessage = "방문 신청 정보를 찾을 수 없습니다.";
            return;
        }

        if (!HasAccess(user, visit))
        {
            ErrorMessage = IsGuestViewer
                ? "비회원 신청 조회에서 이메일 인증 후 확인할 수 있습니다."
                : "해당 방문 신청을 조회할 권한이 없습니다.";
            return;
        }

        Visit = visit;
    }

    /// <summary>
    /// 조회 권한 확인
    /// 1. 관리자(ADMIN, SYSTEM_ADMIN): 전체 조회 가능
    /// 2. 회원: 본인이 신청한 건만 조회 가능
    /// 3. 비회원: 인증된 이메일로 신청한 건만 조회 가능
    /// </summary>
    private bool HasAccess(ClaimsPrincipal user, VisitReserveDto visit)
    {
        if (user.IsInRole("ADMIN") || user.IsInRole("SYSTEM_ADMIN"))
            return true;

        var idClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (int.TryParse(idClaim, out var userId) && visit.ApplicantUserId == userId)
            return true;

        return visit.ApplicantUserId == null && GuestAccess.CanAccess(visit.GuestEmail);
    }

    /// <summary>비회원 신청 취소 확인 처리 (인증 만료 등은 다시 확인)</summary>
    private async Task ConfirmCancelAsync(string? _)
    {
        ShowCancelDialog = false;

        if (!CanGuestCancel)
        {
            await _toast.ShowAsync("취소할 수 없는 신청입니다. 인증이 만료되었다면 다시 인증해주세요.", ToastType.Error);
            return;
        }

        try
        {
            var success = await VisitService.CancelVisitAsync(VisitReserveId);
            Visit = await VisitService.GetVisitDetailAsync(VisitReserveId);

            if (success)
                await _toast.ShowAsync("신청이 취소되었습니다.", ToastType.Success);
            else
                await _toast.ShowAsync("취소할 수 없는 신청입니다.", ToastType.Error);
        }
        catch (InvalidOperationException ex)
        {
            await _toast.ShowAsync(ex.Message, ToastType.Error);
        }
    }

    /// <summary>목록으로 이동 (비회원은 비회원 조회 페이지로 이동)</summary>
    private void GoBack()
    {
        Navigation.NavigateTo(IsGuestViewer ? "/visit/guest/lookup" : "/my/visits");
    }
}
