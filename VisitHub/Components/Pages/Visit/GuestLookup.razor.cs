using Microsoft.AspNetCore.Components;
using VisitHub.Models;
using VisitHub.Services.Mock;

namespace VisitHub.Components.Pages.Visit;

/// <summary>비회원 신청 조회 페이지 code-behind</summary>
public partial class GuestLookup
{
    [Inject] private IMockVisitService VisitService { get; set; } = default!;

    /// <summary>GuestApply에서 신청 완료 후 이메일을 쿼리스트링으로 전달받음</summary>
    [Parameter]
    [SupplyParameterFromQuery]
    public string? Email { get; set; }

    private bool IsVerified { get; set; }
    private string GuestEmail { get; set; } = string.Empty;
    private string InitialEmail { get; set; } = string.Empty;
    private List<VisitReserveDto> Visits { get; set; } = new();

    protected override void OnParametersSet()
    {
        // 쿼리스트링으로 이메일이 전달된 경우 EmailVerificationBox에 초기값 설정
        if (!string.IsNullOrEmpty(Email))
            InitialEmail = Email;
    }

    private async Task OnEmailVerified(string email)
    {
        GuestEmail = email;
        IsVerified = true;
        Visits = await VisitService.GetGuestVisitsByEmailAsync(email);
    }
}
