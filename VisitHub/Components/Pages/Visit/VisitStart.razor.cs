using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace VisitHub.Components.Pages.Visit;

/// <summary>
/// VisitStart 페이지 code-behind.
/// 이미 로그인한 사용자는 /visit/apply로 바로 이동.
/// </summary>
public partial class VisitStart
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthProvider { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        var authState = await AuthProvider.GetAuthenticationStateAsync();
        if (authState.User.Identity?.IsAuthenticated == true)
        {
            // 로그인 상태이면 바로 방문 신청 페이지로 이동
            Navigation.NavigateTo("/visit/apply", replace: true);
        }
    }
}
