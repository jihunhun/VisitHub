using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace VisitHub.Components.Pages;

/// <summary>
/// Home 페이지 code-behind.
/// 로그인 상태이면 /my/visits로 자동 이동.
/// </summary>
public partial class Home
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthProvider { get; set; } = default!;

    /// <summary>페이지 초기화 시 로그인 상태 확인 후 리다이렉트</summary>
    protected override async Task OnInitializedAsync()
    {
        var authState = await AuthProvider.GetAuthenticationStateAsync();
        if (authState.User.Identity?.IsAuthenticated == true)
        {
            // 로그인 상태이면 내 신청 조회로 이동
            Navigation.NavigateTo("/my/visits", replace: true);
        }
    }

    /// <summary>GradeCode를 한국어 등급명으로 변환 (TopBar 표시용)</summary>
    private static string GetGradeName(string? gradeCode) => gradeCode switch
    {
        "SYSTEM_ADMIN" => "최고 관리자",
        "ADMIN" => "관리자",
        "USER" => "일반 유저",
        _ => ""
    };
}
