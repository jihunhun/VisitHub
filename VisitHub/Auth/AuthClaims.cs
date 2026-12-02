using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace VisitHub.Auth;

/// <summary>
/// 로그인 쿠키에 담기는 클레임 생성/비교 헬퍼.
/// 로그인(AuthEndpoints)과 세션 재검증(UserSessionValidator)에서 동일한 형태를 사용한다.
/// </summary>
public static class AuthClaims
{
    public const string GradeCode = "GradeCode";
    public const string SessionId = "SessionId";

    /// <summary>쿠키 인증용 ClaimsPrincipal 생성</summary>
    public static ClaimsPrincipal CreatePrincipal(int userId, string name, string gradeCode, string? email, Guid sessionId)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, name),
            new Claim(ClaimTypes.Role, gradeCode),
            new Claim(ClaimTypes.Email, email ?? string.Empty),
            new Claim(GradeCode, gradeCode),
            new Claim(SessionId, sessionId.ToString()),
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }

    /// <summary>쿠키의 사용자 정보(이름/등급/이메일)가 DB의 최신 정보와 다른지 확인</summary>
    public static bool IsChanged(ClaimsPrincipal principal, string name, string gradeCode, string? email)
    {
        return principal.FindFirst(ClaimTypes.Name)?.Value != name
               || principal.FindFirst(GradeCode)?.Value != gradeCode
               || principal.FindFirst(ClaimTypes.Email)?.Value != (email ?? string.Empty);
    }
}
