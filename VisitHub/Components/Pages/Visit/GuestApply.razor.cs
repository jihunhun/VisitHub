using Microsoft.AspNetCore.Components;
using VisitHub.Auth;
using VisitHub.Domains.Visit;
using VisitHub.Models;

namespace VisitHub.Components.Pages.Visit;

/// <summary>비회원 방문 신청 페이지 code-behind</summary>
public partial class GuestApply
{
    [Inject] private IVisitService VisitService { get; set; } = default!;
    [Inject] private GuestAccessState GuestAccess { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private VisitApplyModel Model { get; set; } = new();
    private bool IsEmailVerified { get; set; }
    private string GuestEmail { get; set; } = string.Empty;
    private bool IsLoading { get; set; }
    private string? ErrorMessage { get; set; }

    protected override void OnInitialized()
    {
        // 비회원의 이메일을 방문자 이메일에도 사용하기 위해 기본값 설정
        Model.Visitors[0].IsPrimary = true;

        // 같은 회로에서 이미 이메일 인증을 마친 경우 인증 단계 생략
        if (GuestAccess.IsVerified)
            OnEmailVerified(GuestAccess.VerifiedEmail!);
    }

    private void OnEmailVerified(string email)
    {
        GuestEmail = email;
        // 인증된 이메일을 방문자 이메일 기본값으로 설정
        Model.Visitors[0].Email = email;
        IsEmailVerified = true;
        ErrorMessage = null;

        // 인증 상태 저장 (조회/상세 페이지에서 재사용)
        GuestAccess.SetVerified(email);
    }

    /// <summary>인증 해제 후 이메일 인증 단계로 복귀 (입력한 신청 정보는 유지)</summary>
    private void ResetVerification()
    {
        GuestAccess.Clear();
        GuestEmail = string.Empty;
        IsEmailVerified = false;
        ErrorMessage = null;
    }

    private async Task HandleSubmitAsync()
    {
        IsLoading = true;
        ErrorMessage = null;

        // 신청서 작성 중 인증 유효 시간이 지난 경우 재인증 요구 (입력한 신청 정보는 유지)
        if (!GuestAccess.CanAccess(GuestEmail))
        {
            ResetVerification();
            ErrorMessage = "인증 시간이 만료되었습니다. 이메일 인증 후 다시 신청해주세요.";
            IsLoading = false;
            return;
        }

        try
        {
            // 비회원 신청: ApplicantUserId = null, PENDING으로 신청 (결재라인 유무에 따라 PENDING/APPROVED 결정)
            await VisitService.CreateVisitAsync(Model, applicantUserId: null, statusCode: "PENDING");
        }
        catch (InvalidOperationException ex)
        {
            ErrorMessage = ex.Message;
            IsLoading = false;
            return;
        }

        // 신청 완료 후 비회원 조회 페이지로 이동
        Navigation.NavigateTo($"/visit/guest/lookup?email={Uri.EscapeDataString(GuestEmail)}");
    }
}
