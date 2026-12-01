using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;
using VisitHub.Auth;
using VisitHub.Components.Shared;
using VisitHub.Domains.Users;
using VisitHub.Models;

namespace VisitHub.Components.Pages.My;

/// <summary>
/// 내 정보 수정 페이지 code-behind.
/// 이름/연락처 수정, 이메일 변경, 비밀번호 변경을 처리한다.
/// 변경된 이름/이메일은 다음 페이지 로드 시 로그인 쿠키에도 반영된다 (UserSessionValidator).
/// </summary>
public partial class MyProfile
{
    [Inject] private IUserService UserService { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthProvider { get; set; } = default!;

    private UserDto? CurrentUser { get; set; }
    private bool IsVerified { get; set; }
    private bool IsLoading { get; set; }
    private ProfileEditModel ProfileModel { get; set; } = new();
    private PasswordChangeModel PasswordModel { get; set; } = new();
    private bool IsPasswordLoading { get; set; }
    private Guid? CurrentSessionId { get; set; }
    private ToastNotification _toast = default!;

    protected override async Task OnInitializedAsync()
    {
        var authState = await AuthProvider.GetAuthenticationStateAsync();

        // 비밀번호 변경 시 현재 세션은 유지하기 위해 세션 ID 보관
        if (Guid.TryParse(authState.User.FindFirst(AuthClaims.SessionId)?.Value, out var sessionId))
            CurrentSessionId = sessionId;

        var idClaim = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (int.TryParse(idClaim, out var userId))
        {
            CurrentUser = await UserService.GetUserByIdAsync(userId);
            if (CurrentUser != null)
            {
                ProfileModel.Name = CurrentUser.Name;
                ProfileModel.Mobile = CurrentUser.Mobile;
            }
        }
    }

    /// <summary>본인 확인: 현재 등록된 이메일로만 인증코드 발송 허용</summary>
    private Task<string?> ValidateCurrentEmail(string email)
    {
        var isCurrentEmail = string.Equals(email, CurrentUser?.Email, StringComparison.OrdinalIgnoreCase);
        return Task.FromResult(isCurrentEmail ? null : "현재 등록된 이메일로만 본인 확인을 할 수 있습니다.");
    }

    /// <summary>이메일 변경: 현재 이메일이나 이미 가입된 이메일로는 인증코드 발송 차단</summary>
    private async Task<string?> ValidateNewEmail(string email)
    {
        if (string.Equals(email, CurrentUser?.Email, StringComparison.OrdinalIgnoreCase))
            return "현재 이메일과 다른 이메일을 입력해주세요.";

        var isDuplicate = await UserService.IsEmailDuplicateAsync(email);
        return isDuplicate ? "이미 가입된 이메일입니다." : null;
    }

    private void OnEmailVerified(string email)
    {
        // 발송 전 검증(ValidateCurrentEmail)을 통과한 현재 이메일만 본인 확인으로 인정
        IsVerified = string.Equals(email, CurrentUser?.Email, StringComparison.OrdinalIgnoreCase);
    }

    private async Task OnNewEmailVerified(string newEmail)
    {
        if (CurrentUser == null) return;

        try
        {
            var success = await UserService.ChangeEmailAsync(CurrentUser.UserId, newEmail);
            if (!success)
            {
                await _toast.ShowAsync("사용자 정보를 찾을 수 없습니다.", ToastType.Error);
                return;
            }

            CurrentUser.Email = newEmail;
            await _toast.ShowAsync("이메일이 변경되었습니다.", ToastType.Success);
        }
        catch (InvalidOperationException ex)
        {
            await _toast.ShowAsync(ex.Message, ToastType.Error);
        }
    }

    private async Task HandleSaveAsync()
    {
        if (CurrentUser == null) return;
        IsLoading = true;

        try
        {
            var success = await UserService.UpdateProfileAsync(
                CurrentUser.UserId, ProfileModel.Name, ProfileModel.Mobile);

            if (!success)
            {
                await _toast.ShowAsync("사용자 정보를 찾을 수 없습니다.", ToastType.Error);
                return;
            }

            CurrentUser.Name = ProfileModel.Name;
            CurrentUser.Mobile = ProfileModel.Mobile;

            await _toast.ShowAsync("정보가 저장되었습니다.", ToastType.Success);
        }
        catch (InvalidOperationException ex)
        {
            await _toast.ShowAsync(ex.Message, ToastType.Error);
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>비밀번호 변경 폼 제출 처리</summary>
    private async Task HandleChangePasswordAsync()
    {
        if (CurrentUser == null) return;
        IsPasswordLoading = true;

        try
        {
            var success = await UserService.ChangePasswordAsync(
                CurrentUser.UserId, PasswordModel.CurrentPassword, PasswordModel.NewPassword, CurrentSessionId);

            if (!success)
            {
                await _toast.ShowAsync("사용자 정보를 찾을 수 없습니다.", ToastType.Error);
                return;
            }

            // 입력값 초기화 (비밀번호가 화면 상태에 남지 않도록)
            PasswordModel = new();
            await _toast.ShowAsync("비밀번호가 변경되었습니다.", ToastType.Success);
        }
        catch (InvalidOperationException ex)
        {
            await _toast.ShowAsync(ex.Message, ToastType.Error);
        }
        finally
        {
            IsPasswordLoading = false;
        }
    }

    /// <summary>내 정보 수정 폼 모델</summary>
    private class ProfileEditModel
    {
        [Required(ErrorMessage = "이름을 입력해주세요.")]
        public string Name { get; set; } = string.Empty;
        public string? Mobile { get; set; }
    }

    /// <summary>비밀번호 변경 폼 모델 (규칙은 회원가입/비밀번호 재설정과 동일)</summary>
    private class PasswordChangeModel
    {
        [Required(ErrorMessage = "현재 비밀번호를 입력해주세요.")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "새 비밀번호를 입력해주세요.")]
        [MinLength(6, ErrorMessage = "비밀번호는 6자 이상이어야 합니다.")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "비밀번호 확인을 입력해주세요.")]
        [Compare(nameof(NewPassword), ErrorMessage = "비밀번호가 일치하지 않습니다.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
