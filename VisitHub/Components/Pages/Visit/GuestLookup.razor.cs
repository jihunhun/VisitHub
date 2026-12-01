using Microsoft.AspNetCore.Components;
using VisitHub.Auth;
using VisitHub.Domains.Visit;
using VisitHub.Models;

namespace VisitHub.Components.Pages.Visit;

/// <summary>비회원 신청 조회 페이지 code-behind</summary>
public partial class GuestLookup
{
    [Inject] private IVisitService VisitService { get; set; } = default!;
    [Inject] private GuestAccessState GuestAccess { get; set; } = default!;

    /// <summary>GuestApply에서 신청 완료 후 이메일을 쿼리스트링으로 전달받음</summary>
    [Parameter]
    [SupplyParameterFromQuery]
    public string? Email { get; set; }

    private bool IsVerified { get; set; }
    private string GuestEmail { get; set; } = string.Empty;
    private string InitialEmail { get; set; } = string.Empty;
    private List<VisitReserveDto> Visits { get; set; } = new();

    protected override async Task OnInitializedAsync()
    {
        // 같은 회로에서 이미 인증한 이메일이면 재인증 없이 목록 조회
        // (쿼리스트링 이메일이 인증된 이메일과 다르면 새로 인증 필요)
        if (GuestAccess.IsVerified && (string.IsNullOrEmpty(Email) || GuestAccess.CanAccess(Email)))
            await LoadVisitsAsync(GuestAccess.VerifiedEmail!);
    }

    protected override void OnParametersSet()
    {
        // 쿼리스트링으로 이메일이 전달된 경우 EmailVerificationBox에 초기값 설정
        if (!string.IsNullOrEmpty(Email))
            InitialEmail = Email;
    }

    private async Task OnEmailVerified(string email)
    {
        // 인증 상태 저장 (상세 페이지 접근 권한 확인에 사용)
        GuestAccess.SetVerified(email);
        await LoadVisitsAsync(email);
    }

    /// <summary>인증 해제 후 이메일 인증 단계로 복귀</summary>
    private void ResetVerification()
    {
        GuestAccess.Clear();
        IsVerified = false;
        GuestEmail = string.Empty;
        InitialEmail = string.Empty;
        Visits = new();
    }

    /// <summary>인증된 이메일의 신청 목록 조회</summary>
    private async Task LoadVisitsAsync(string email)
    {
        GuestEmail = email;
        IsVerified = true;
        Visits = await VisitService.GetGuestVisitsAsync(email);
    }
}
