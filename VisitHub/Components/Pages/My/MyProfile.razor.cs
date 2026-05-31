using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;
using VisitHub.Components.Shared;
using VisitHub.Models;
using VisitHub.Services.Mock;

namespace VisitHub.Components.Pages.My;

/// <summary>내 정보 수정 페이지 code-behind</summary>
public partial class MyProfile
{
    [Inject] private IMockUserManageService UserService { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthProvider { get; set; } = default!;

    private UserDto? CurrentUser { get; set; }
    private bool IsVerified { get; set; }
    private bool IsLoading { get; set; }
    private ProfileEditModel ProfileModel { get; set; } = new();
    private ToastNotification _toast = default!;

    protected override async Task OnInitializedAsync()
    {
        var authState = await AuthProvider.GetAuthenticationStateAsync();
        var idClaim = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (int.TryParse(idClaim, out var userId))
        {
            CurrentUser = await UserService.GetUserByIdAsync(userId);
            if (CurrentUser != null)
            {
                ProfileModel.Name = CurrentUser.Name;
                ProfileModel.Mobile = CurrentUser.Mobile;
                ProfileModel.BirthDate = CurrentUser.BirthDate;
            }
        }
    }

    private void OnEmailVerified(string email)
    {
        IsVerified = true;
    }

    private void OnNewEmailVerified(string newEmail)
    {
        // 새 이메일로 변경 (Mock: 표시만)
        if (CurrentUser != null)
            CurrentUser.Email = newEmail;
    }

    private async Task HandleSaveAsync()
    {
        if (CurrentUser == null) return;
        IsLoading = true;

        // Mock: 500ms 지연
        await Task.Delay(500);

        CurrentUser.Name = ProfileModel.Name;
        CurrentUser.Mobile = ProfileModel.Mobile;
        CurrentUser.BirthDate = ProfileModel.BirthDate;

        IsLoading = false;
        await _toast.ShowAsync("정보가 저장되었습니다.", ToastType.Success);
    }

    /// <summary>내 정보 수정 폼 모델</summary>
    private class ProfileEditModel
    {
        [Required(ErrorMessage = "이름을 입력해주세요.")]
        public string Name { get; set; } = string.Empty;
        public string? Mobile { get; set; }
        public DateOnly? BirthDate { get; set; }
    }
}
