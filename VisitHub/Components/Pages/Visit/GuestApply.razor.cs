using Microsoft.AspNetCore.Components;
using VisitHub.Models;
using VisitHub.Services.Mock;

namespace VisitHub.Components.Pages.Visit;

/// <summary>비회원 방문 신청 페이지 code-behind</summary>
public partial class GuestApply
{
    [Inject] private IMockVisitService VisitService { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private VisitApplyModel Model { get; set; } = new();
    private bool IsEmailVerified { get; set; }
    private string GuestEmail { get; set; } = string.Empty;
    private bool IsLoading { get; set; }

    protected override async Task OnInitializedAsync()
    {
        // 비회원의 이메일을 방문자 이메일에도 사용하기 위해 기본값 설정
        Model.Visitors[0].IsPrimary = true;
    }

    private void OnEmailVerified(string email)
    {
        GuestEmail = email;
        // 인증된 이메일을 방문자 이메일 기본값으로 설정
        Model.Visitors[0].Email = email;
        IsEmailVerified = true;
    }

    private async Task HandleSubmitAsync()
    {
        IsLoading = true;

        // 비회원 신청: ApplicantUserId = null, PENDING으로 신청 (결재라인에 따라 자동 처리)
        await VisitService.CreateVisitAsync(Model, applicantUserId: null, statusCode: "PENDING");

        // 신청 완료 후 비회원 조회 페이지로 이동
        Navigation.NavigateTo($"/visit/guest/lookup?email={Uri.EscapeDataString(GuestEmail)}");
    }
}
