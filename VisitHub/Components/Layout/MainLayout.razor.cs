using Microsoft.AspNetCore.Components;
using VisitHub.Auth;

namespace VisitHub.Components.Layout;

/// <summary>MainLayout code-behind: 로그아웃 처리 및 등급명 변환</summary>
public partial class MainLayout
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    /// <summary>로그아웃 버튼 클릭 처리</summary>
    private async Task HandleLogout()
    {
        // NavigationTo()는 동기 메서드라 await이 필요 없지만 void로 변경 시 blazor 내부에서 예외처리가 안되기에 async 사용
        Navigation.NavigateTo("/auth/signout", forceLoad: true);
    }

    /// <summary>GradeCode를 한국어 등급명으로 변환</summary>
    private static string GetGradeName(string? gradeCode) => gradeCode switch
    {
        "SYSTEM_ADMIN" => "최고 관리자",
        "ADMIN" => "관리자",
        "USER" => "일반 유저",
        _ => "알 수 없음"
    };
}
