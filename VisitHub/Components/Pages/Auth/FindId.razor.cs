using Microsoft.AspNetCore.Components;
using VisitHub.Domains.Users;

namespace VisitHub.Components.Pages.Auth;

/// <summary>FindId 페이지 code-behind</summary>
public partial class FindId
{
    [Inject] private IUserService UserService { get; set; } = default!;
    
    private bool IsFound { get; set; }
    private string MaskedLoginId { get; set; } = string.Empty;

    /// <summary>
    /// 이메일 인증 완료 시 호출.
    /// 해당 이메일의 LoginID를 마스킹하여 표시한다.
    /// </summary>
    private async Task OnEmailVerified(string email)
    {
        // 이메일로 사용자 찾기
        var loginId = await UserService.FindLoginId(email);

        if (!string.IsNullOrEmpty(loginId))
        {
            // 아이디 마스킹 (앞 2자리 + *** + 뒤 2자리)
            if (loginId.Length > 4)
            {
                MaskedLoginId = loginId[..2] + new string('*', loginId.Length - 4) + loginId[^2..];
            }
            else
            {
                MaskedLoginId = loginId[..1] + new string('*', loginId.Length - 1);
            }

            IsFound = true;
        }
        else
        {
            MaskedLoginId = "해당 이메일로 가입된 계정이 없습니다.";
            IsFound = true;
        }
    }
}
