using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using VisitHub.Components.Shared;
using VisitHub.Domains.Users;
using VisitHub.Models;

namespace VisitHub.Components.Pages.SystemAdmin;

/// <summary>유저 관리 페이지 code-behind (SYSTEM_ADMIN 전용)</summary>
public partial class UserManage
{
    [Inject] private IUserService UserService { get; set; } = default!;

    private List<UserDto> Users { get; set; } = new();
    private string Keyword { get; set; } = string.Empty;
    private const int PageSize = 8;
    private int CurrentPage { get; set; } = 1;

    private IEnumerable<UserDto> PagedUsers =>
        Users.Skip((CurrentPage - 1) * PageSize).Take(PageSize);

    // 등급 변경 다이얼로그
    private bool ShowGradeDialog { get; set; }
    private UserDto? GradeTargetUser { get; set; }
    private string NewGradeCode { get; set; } = string.Empty;
    private string GradeDialogMessage => GradeTargetUser != null
        ? $"{GradeTargetUser.Name}님의 등급을 '{GetGradeName(NewGradeCode)}'(으)로 변경하시겠습니까?"
        : string.Empty;

    // 활성/비활성 다이얼로그
    private bool ShowToggleDialog { get; set; }
    private UserDto? ToggleTargetUser { get; set; }

    // 비밀번호 초기화 다이얼로그
    private bool ShowResetPwDialog { get; set; }
    private UserDto? ResetPwTargetUser { get; set; }

    private ToastNotification _toast = default!;
    private string? ErrorMessage { get; set; }
    
    private bool IsLoading  { get; set; }
    private bool ShowCreateModal { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await LoadUsersAsync();
    }

    private async Task LoadUsersAsync()
    {
        if (IsLoading) return;
        
        IsLoading = true;
        try
        {
            Users = await UserService.GetAllUsersAsync(
                string.IsNullOrWhiteSpace(Keyword) ? null : Keyword);
            CurrentPage = 1;
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task HandleKeydownAsync(KeyboardEventArgs e)
    {
        if (e.Key == "Enter")
            await LoadUsersAsync();
    }

    private async Task OnUserCreated()
    {
        ShowCreateModal = false;
        await LoadUsersAsync();
        await _toast.ShowAsync("유저가 성공적으로 생성되었습니다.", ToastType.Success);
    }

    /// <summary>등급 변경 select 변경 시 확인 다이얼로그 표시</summary>
    private Task OnGradeSelectChange(UserDto user, string? newGrade)
    {
        if (string.IsNullOrEmpty(newGrade) || newGrade == user.GradeCode) return Task.CompletedTask;

        GradeTargetUser = user;
        NewGradeCode = newGrade;
        ShowGradeDialog = true;
        return Task.CompletedTask;
    }

    private async Task ConfirmGradeChangeAsync(string? _)
    {
        ShowGradeDialog = false;
        if (GradeTargetUser == null) return;

        var result = await UserService.ChangeGradeAsync(GradeTargetUser.UserId, NewGradeCode);
        if (!result.IsSuccess)
        {
            await _toast.ShowAsync(result.Message, ToastType.Error);
            return;
        }

        await LoadUsersAsync();
        await _toast.ShowAsync($"{GradeTargetUser.Name}님의 등급이 변경되었습니다.", ToastType.Success);
    }

    private void OpenToggleDialog(UserDto user)
    {
        ToggleTargetUser = user;
        ShowToggleDialog = true;
    }

    private async Task ConfirmToggleAsync(string? _)
    {
        ShowToggleDialog = false;
        if (ToggleTargetUser == null) return;

        var result = await UserService.ToggleActiveAsync(ToggleTargetUser.UserId);
        if (!result.IsSuccess)
        {
            await _toast.ShowAsync(result.Message, ToastType.Error);
            return;
        }

        await LoadUsersAsync();
        await _toast.ShowAsync($"처리되었습니다.", ToastType.Success);
    }

    private void OpenResetPwDialog(UserDto user)
    {
        ResetPwTargetUser = user;
        ShowResetPwDialog = true;
    }

    private async Task ConfirmResetPasswordAsync(string? _)
    {
        ShowResetPwDialog = false;
        if (ResetPwTargetUser == null) return;

        var result = await UserService.ResetPasswordAsync(ResetPwTargetUser.UserId);
        if (!result.IsSuccess)
        {
            await _toast.ShowAsync(result.Message, ToastType.Error);
            return;
        }

        await _toast.ShowAsync($"{ResetPwTargetUser.Name}님의 비밀번호가 초기화되었습니다.", ToastType.Success);
    }

    private static string GetGradeName(string? gradeCode) => gradeCode switch
    {
        "SYSTEM_ADMIN" => "최고 관리자",
        "ADMIN" => "관리자",
        _ => "일반 유저"
    };
}
