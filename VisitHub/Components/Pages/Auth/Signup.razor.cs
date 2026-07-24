using Microsoft.AspNetCore.Components;
using VisitHub.Domains.Users;
using VisitHub.Models;

namespace VisitHub.Components.Pages.Auth;

/// <summary>Signup 페이지 code-behind</summary>
public partial class Signup
{
    [Inject] private IUserService UserService { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private SignupModel Model { get; set; } = new();
    private bool IsLoading { get; set; }
    private string? ErrorMessage { get; set; }
    private bool IsSubmitAttempted { get; set; }

    // 아이디 중복 확인 상태
    private bool LoginIdChecked { get; set; }
    private bool IsLoginIdAvailable { get; set; }

    /// <summary>아이디 중복 확인</summary>
    private async Task CheckLoginIdAsync()
    {
        if (string.IsNullOrWhiteSpace(Model.LoginId)) return;

        var isDuplicate = await UserService.IsLoginIdDuplicateAsync(Model.LoginId);
        IsLoginIdAvailable = !isDuplicate;
        LoginIdChecked = true;
    }

    /// <summary>EmailVerificationBox에서 이메일 인증 완료 시 호출</summary>
    private void OnEmailVerified(string email)
    {
        Model.Email = email;
        Model.EmailVerified = true;
    }

    /// <summary>회원가입 폼 제출 처리</summary>
    private async Task HandleSignupAsync()
    {
        IsSubmitAttempted = true;

        // 이메일 인증 미완료 체크
        if (!Model.EmailVerified)
        {
            ErrorMessage = "이메일 인증을 완료해주세요.";
            return;
        }

        IsLoading = true;
        ErrorMessage = null;

        try
        {
            var success = await UserService.SignupAsync(Model);

            if (success)
            {
                // 회원가입 성공 후 로그인 페이지로 이동
                Navigation.NavigateTo("/login");
            }
            else
            {
                ErrorMessage = "회원가입에 실패했습니다. 다시 시도해주세요.";
            }
        }
        catch (InvalidOperationException ex)
        {
            // service에서 throw한 예외
            ErrorMessage = ex.Message;
        }
        catch (Exception)
        {
            // 예상치 못한 예외
            ErrorMessage = "일시적인 오류가 발생했습니다. 잠시 후 다시 시도해주세요.";
        }
        finally
        {
            IsLoading = false;
        }
    }
    
    /// <summary>이메일 중복 검사 — EmailVerificationBox에 콜백으로 전달</summary>
    private async Task<string?> ValidateEmailForSignup(string email)
    {
        var isDuplicate = await UserService.IsEmailDuplicateAsync(email);
        return isDuplicate ? "이미 가입된 이메일입니다." : null;
    }
}
