using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace VisitHub.Auth;

/// <summary>
/// 백엔드 미완성 단계에서 사용하는 Mock 인증 상태 프로바이더.
/// 실제 Cookie 없이 메모리 내 ClaimsPrincipal을 유지하며
/// AuthorizeView, [Authorize] 등 Blazor 인증 기능을 정상 동작시킨다.
/// 실제 배포 시 CookieAuthenticationStateProvider 등으로 교체한다.
/// </summary>
public class MockAuthStateProvider : AuthenticationStateProvider
{
    // 현재 로그인한 사용자의 클레임 정보. 비로그인 시 null.
    private ClaimsPrincipal _currentUser = new ClaimsPrincipal(new ClaimsIdentity());

    /// <summary>
    /// Blazor가 인증 상태를 요청할 때 호출된다.
    /// </summary>
    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        return Task.FromResult(new AuthenticationState(_currentUser));
    }

    /// <summary>
    /// 로그인 처리: ClaimsPrincipal을 설정하고 Blazor에 상태 변경을 알린다.
    /// </summary>
    /// <param name="userId">사용자 ID</param>
    /// <param name="name">사용자 이름</param>
    /// <param name="gradeCode">권한 코드 (USER / ADMIN / SYSTEM_ADMIN)</param>
    /// <param name="email">이메일</param>
    public Task SignInAsync(int userId, string name, string gradeCode, string email)
    {
        var claims = new List<Claim>
        {
            // NameIdentifier: 사용자 ID 저장
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            // Name: 사용자 이름 (AuthorizeView Context에서 auth.User.Identity?.Name으로 접근)
            new Claim(ClaimTypes.Name, name),
            // Role: 권한 코드 (AuthorizeView Roles="ADMIN,SYSTEM_ADMIN" 형태로 사용)
            new Claim(ClaimTypes.Role, gradeCode),
            // 이메일 추가 정보
            new Claim(ClaimTypes.Email, email),
            // 커스텀 클레임: 등급 코드를 별도로도 저장
            new Claim("GradeCode", gradeCode),
        };

        // "MockAuth": 인증 스키마 이름. IsAuthenticated = true 상태가 된다.
        var identity = new ClaimsIdentity(claims, "MockAuth");
        _currentUser = new ClaimsPrincipal(identity);

        // Blazor에 인증 상태 변경 알림 → AuthorizeView 등 즉시 리렌더링
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());

        return Task.CompletedTask;
    }

    /// <summary>
    /// 로그아웃 처리: 빈 ClaimsPrincipal으로 초기화한다.
    /// </summary>
    public Task SignOutAsync()
    {
        _currentUser = new ClaimsPrincipal(new ClaimsIdentity());
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        return Task.CompletedTask;
    }

    /// <summary>
    /// 현재 로그인한 사용자의 GradeCode를 반환한다.
    /// 비로그인 시 null 반환.
    /// </summary>
    public string? GetCurrentGradeCode()
    {
        return _currentUser.FindFirst("GradeCode")?.Value;
    }

    /// <summary>
    /// 현재 로그인한 사용자의 ID를 반환한다.
    /// 비로그인 시 null 반환.
    /// </summary>
    public int? GetCurrentUserId()
    {
        var value = _currentUser.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(value, out var id) ? id : null;
    }
}
