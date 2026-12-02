using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using VisitHub.Domains.Visit;
using VisitHub.Models;

namespace VisitHub.Components.Pages.Visit;

/// <summary>
/// 회원/관리자용 방문 신청 상세 페이지 code-behind.
/// 관리자는 전체, 회원은 본인이 신청한 건만 조회할 수 있다.
/// (비회원 상세는 GuestVisitDetail에서 처리)
/// </summary>
public partial class VisitDetail
{
    [Inject] private IVisitService VisitService { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthProvider { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    /// <summary>URL 경로 파라미터 (/visits/{VisitReserveId})</summary>
    [Parameter]
    public int VisitReserveId { get; set; }

    private VisitReserveDto? Visit { get; set; }
    private string? ErrorMessage { get; set; }

    protected override async Task OnInitializedAsync()
    {
        var authState = await AuthProvider.GetAuthenticationStateAsync();

        var visit = await VisitService.GetVisitDetailAsync(VisitReserveId);
        if (visit == null)
        {
            ErrorMessage = "방문 신청 정보를 찾을 수 없습니다.";
            return;
        }

        if (!HasAccess(authState.User, visit))
        {
            ErrorMessage = "해당 방문 신청을 조회할 권한이 없습니다.";
            return;
        }

        Visit = visit;
    }

    /// <summary>
    /// 조회 권한 확인
    /// 1. 관리자(ADMIN, SYSTEM_ADMIN): 전체 조회 가능
    /// 2. 회원: 본인이 신청한 건만 조회 가능
    /// </summary>
    private static bool HasAccess(ClaimsPrincipal user, VisitReserveDto visit)
    {
        if (user.IsInRole("ADMIN") || user.IsInRole("SYSTEM_ADMIN"))
            return true;

        var idClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(idClaim, out var userId) && visit.ApplicantUserId == userId;
    }

    /// <summary>목록으로 이동</summary>
    private void GoBack()
    {
        Navigation.NavigateTo("/my/visits");
    }
}
