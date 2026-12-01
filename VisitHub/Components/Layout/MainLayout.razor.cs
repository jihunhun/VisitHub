namespace VisitHub.Components.Layout;

/// <summary>MainLayout code-behind: 등급명 변환 (로그아웃은 /auth/signout 폼 POST로 처리)</summary>
public partial class MainLayout
{
    /// <summary>GradeCode를 한국어 등급명으로 변환</summary>
    private static string GetGradeName(string? gradeCode) => gradeCode switch
    {
        "SYSTEM_ADMIN" => "최고 관리자",
        "ADMIN" => "관리자",
        "USER" => "일반 유저",
        _ => "알 수 없음"
    };
}
