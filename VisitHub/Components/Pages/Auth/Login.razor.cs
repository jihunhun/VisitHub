using Microsoft.AspNetCore.Components;
using VisitHub.Auth;
using VisitHub.Domains.Users;
using VisitHub.Models;
using VisitHub.Services.Mock;

namespace VisitHub.Components.Pages.Auth;

/// <summary>Login 페이지 code-behind</summary>
public partial class Login
{
    [Inject] private IUserService UserService { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    [Parameter]
    [SupplyParameterFromQuery]
    public string? ReturnUrl { get; set; }

    private LoginModel Model { get; set; } = new();
    private bool IsLoading { get; set; }
    private string? ErrorMessage { get; set; }

    private async Task HandleLoginAsync()
    {
        IsLoading = true;
        ErrorMessage = null;

        var result = await UserService.ValidateLoginAsync(Model.LoginId, Model.Password);

        if (result.IsSuccess && result.User != null)
        {
            // 인증 상태 업데이트 (EscapeDataString)
            Navigation.NavigateTo(
                $"/auth/signin" +
                $"?userId={result.User.UserId}" +
                $"&name={Uri.EscapeDataString(result.User.Name)}" +
                $"&gradeCode={Uri.EscapeDataString(result.User.GradeCode)}" +
                $"&email={Uri.EscapeDataString(result.User.Email)}",
                forceLoad: true
            );
        }
        else
        {
            ErrorMessage = result.ErrorMessage ?? "로그인에 실패했습니다.";
            IsLoading = false;
        }
    }
}
