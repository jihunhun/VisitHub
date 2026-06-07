using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace VisitHub.Auth;

public class CookieAuthStateProvider : AuthenticationStateProvider
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    
    public CookieAuthStateProvider(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }
    
    /// <summary>
    /// 쿠키에서 유저 정보를 찾아서 반환
    /// </summary>
    /// <returns></returns>
    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var user = _httpContextAccessor.HttpContext?.User
                   ?? new ClaimsPrincipal(new ClaimsIdentity());

        return Task.FromResult(new AuthenticationState(user));
    }
    
    /// <summary>
    /// 현재 로그인한 사용자의 GradeCode를 반환한다.
    /// 비로그인 시 null 반환.
    /// </summary>
    public string? GetCurrentGradeCode()
    {
        return _httpContextAccessor.HttpContext?.User.FindFirst("GradeCode")?.Value;
    }

    /// <summary>
    /// 현재 로그인한 사용자의 ID를 반환한다.
    /// 비로그인 시 null 반환.
    /// </summary>
    public int? GetCurrentUserId()
    {
        var value = _httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(value, out var id) ? id : null;
    }
}