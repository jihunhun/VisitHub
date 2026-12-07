using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using VisitHub.Domains.Users;

namespace VisitHub.Components.Pages.Auth;

/// <summary>ResetPassword 페이지 code-behind</summary>
public partial class ResetPassword
{
    [Inject] private IUserService userService { get; set; } = default!;
    
    private bool EmailVerified { get; set; }
    private bool IsCompleted { get; set; }
    private bool IsLoading { get; set; }
    private string? ErrorMessage { get; set; }
    private ResetPasswordModel PasswordModel { get; set; } = new();

    private string _verifiedEmail = string.Empty;

    private void OnEmailVerified(string email)
    {
        EmailVerified = true;
        _verifiedEmail = email;
    }

    private async Task HandleResetAsync()
    {
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            // 이메일로 유저 검색 후 패스워드 업데이트
            var result = await userService.UpdateUserPassword(_verifiedEmail, PasswordModel.NewPassword);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message;
                return;
            }

            IsCompleted = true;
        }
        catch (Exception)
        {
            ErrorMessage = "비밀번호 변경 중 오류가 발생했습니다. 잠시 후 다시 시도해주세요.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>새 비밀번호 입력 모델</summary>
    private class ResetPasswordModel
    {
        [Required(ErrorMessage = "새 비밀번호를 입력해주세요.")]
        [MinLength(6, ErrorMessage = "비밀번호는 6자 이상이어야 합니다.")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "비밀번호 확인을 입력해주세요.")]
        [Compare(nameof(NewPassword), ErrorMessage = "비밀번호가 일치하지 않습니다.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
