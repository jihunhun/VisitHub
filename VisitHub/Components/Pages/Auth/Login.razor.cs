using Microsoft.AspNetCore.Components;

namespace VisitHub.Components.Pages.Auth;

/// <summary>
/// Login 페이지 code-behind.
/// 로그인 처리는 /auth/signin(POST)에서 하며, 이 페이지는 실패 사유만 표시한다.
/// </summary>
public partial class Login
{
    /// <summary>로그인 후 돌아갈 경로 (RedirectToLogin에서 전달)</summary>
    [Parameter]
    [SupplyParameterFromQuery]
    public string? ReturnUrl { get; set; }

    /// <summary>로그인 실패 사유 코드 (/auth/signin에서 전달)</summary>
    [Parameter]
    [SupplyParameterFromQuery]
    public string? Error { get; set; }

    private string? ErrorMessage => Error switch
    {
        "invalid" => "아이디 또는 비밀번호가 올바르지 않습니다.",
        "too-many-requests" => "로그인 시도가 너무 많습니다. 1분 후 다시 시도해주세요.",
        "idle" => "장시간 사용하지 않아 자동으로 로그아웃되었습니다. 다시 로그인해주세요.",
        null or "" => null,
        _ => "로그인에 실패했습니다."
    };
}
