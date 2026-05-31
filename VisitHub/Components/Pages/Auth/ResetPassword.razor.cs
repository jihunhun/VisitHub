using System.ComponentModel.DataAnnotations;

namespace VisitHub.Components.Pages.Auth;

/// <summary>ResetPassword 페이지 code-behind</summary>
public partial class ResetPassword
{
    private bool EmailVerified { get; set; }
    private bool IsCompleted { get; set; }
    private bool IsLoading { get; set; }
    private ResetPasswordModel PasswordModel { get; set; } = new();

    private void OnEmailVerified(string email)
    {
        EmailVerified = true;
    }

    private async Task HandleResetAsync()
    {
        IsLoading = true;

        // Mock: 500ms 지연으로 API 호출 시뮬레이션
        await Task.Delay(500);

        IsCompleted = true;
        IsLoading = false;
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
