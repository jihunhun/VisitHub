using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace VisitHub.Components.Pages.Auth;

/// <summary>
/// Login 페이지 code-behind.
/// 로그인 처리는 /auth/signin(POST)에서 하며, 이 페이지는 실패 사유만 표시한다.
/// </summary>
public partial class Login
{
    [Inject] private IJSRuntime JS { get; set; } = default!;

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

    /// <summary>
    /// 화면 표시 후 입력칸 상태 복원 (input-helpers.js의 visitHubLogin)
    /// - 아이디/비밀번호 오류, 시도 횟수 초과: 입력했던 아이디를 채우고 비밀번호 칸에 포커스
    /// - 그 외(첫 진입, 자동 로그아웃 등): 아이디 칸에 포커스
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        var keepLoginId = Error is "invalid" or "too-many-requests";
        await JS.InvokeVoidAsync("visitHubLogin.restore", keepLoginId);
    }
}
