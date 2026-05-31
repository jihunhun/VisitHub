using Microsoft.AspNetCore.Components;
using VisitHub.Auth;
using VisitHub.Models;
using VisitHub.Services.Mock;

namespace VisitHub.Components.Pages.Auth;

/// <summary>Login 페이지 code-behind</summary>
public partial class Login
{
    [Inject] private IMockAuthService AuthService { get; set; } = default!;
    [Inject] private MockAuthStateProvider AuthStateProvider { get; set; } = default!;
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

        var result = await AuthService.ValidateLoginAsync(Model.LoginId, Model.Password);

        if (result.IsSuccess && result.User != null)
        {
            // 1. 인증 상태 업데이트
            await AuthStateProvider.SignInAsync(
                result.User.UserId,
                result.User.Name,
                result.User.GradeCode,
                result.User.Email);

            // 2. 상태 변경이 Blazor 렌더링 파이프라인에 전파되도록 대기
            await Task.Yield();

            // 3. ReturnUrl이 있으면 해당 경로로, 없으면 내 방문 목록으로 이동
            var target = !string.IsNullOrEmpty(ReturnUrl) ? ReturnUrl : "/my/visits";
            Navigation.NavigateTo(target, replace: true);
        }
        else
        {
            ErrorMessage = result.ErrorMessage ?? "로그인에 실패했습니다.";
            IsLoading = false;
        }
    }
}
