using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using VisitHub.Infrastructure.Data;
using VisitHub.Infrastructure.Data.Entities;

namespace VisitHub.Auth;

/// <summary>
/// 로그인 세션 유효성 검증.
/// 쿠키가 유효해도 아래 경우에는 로그인 상태를 무효화한다.
/// 1. UserSession이 폐기(로그아웃 등)되었거나 만료된 경우
/// 2. 계정이 비활성화되었거나 삭제된 경우
/// </summary>
public class UserSessionValidator
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public UserSessionValidator(IDbContextFactory<AppDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    /// <summary>
    /// 세션이 유효하면 최신 사용자 정보(등급 포함)를 반환하고, 무효하면 null 반환
    /// </summary>
    public async Task<User?> GetValidUserAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default)
    {
        var userIdStr = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var sessionIdStr = principal.FindFirst(AuthClaims.SessionId)?.Value;

        if (!int.TryParse(userIdStr, out var userId) || !Guid.TryParse(sessionIdStr, out var sessionId))
            return null;

        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);

        // 1. 세션 확인
        var session = await db.UserSessions.AsNoTracking()
            .FirstOrDefaultAsync(s => s.SessionId == sessionId && s.UserId == userId, cancellationToken);

        if (session is null || session.RevokedAt != null || session.ExpiresAt <= DateTime.UtcNow)
            return null;

        // 2. 계정 확인
        var user = await db.Users.AsNoTracking()
            .Include(u => u.Grade)
            .FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken);

        if (user is null || !user.IsActive)
            return null;

        return user;
    }

    /// <summary>
    /// 쿠키 인증 이벤트(OnValidatePrincipal): HTTP 요청마다 세션 확인.
    /// 무효하면 로그아웃 처리, 이름/등급/이메일이 바뀌었으면 쿠키 클레임을 최신 정보로 갱신한다.
    /// </summary>
    public static async Task ValidatePrincipalAsync(CookieValidatePrincipalContext context)
    {
        if (context.Principal is null) return;

        var validator = context.HttpContext.RequestServices.GetRequiredService<UserSessionValidator>();
        var user = await validator.GetValidUserAsync(context.Principal, context.HttpContext.RequestAborted);

        if (user is null)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }

        if (AuthClaims.IsChanged(context.Principal, user.Name, user.Grade.GradeCode, user.Email))
        {
            var sessionId = Guid.Parse(context.Principal.FindFirst(AuthClaims.SessionId)!.Value);
            context.ReplacePrincipal(AuthClaims.CreatePrincipal(user.UserId, user.Name, user.Grade.GradeCode, user.Email, sessionId));
            context.ShouldRenew = true;
        }
    }
}
