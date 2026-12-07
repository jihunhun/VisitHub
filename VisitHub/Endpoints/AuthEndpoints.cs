using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VisitHub.Auth;
using VisitHub.Domains.Users;
using VisitHub.Infrastructure.Data;
using VisitHub.Infrastructure.Data.Entities;

namespace VisitHub.Endpoints;

public static class AuthEndpoints
{
    /// <summary>로그인 요청 제한 정책 이름 (Program.cs의 RateLimiter 설정에서 사용)</summary>
    public const string LoginRateLimitPolicy = "login";

    public static void MapAuthEndpoints(this WebApplication app)
    {
        // 로그인 Minimal API (아이디/비밀번호 검증 후 쿠키 생성)
        // [FromForm] 바인딩을 사용하므로 안티포저리 토큰이 자동으로 검증된다.
        app.MapPost("/auth/signin", async (HttpContext httpcontext,
            IUserService userService,
            IDbContextFactory<AppDbContext> dbFactory,
            [FromForm] string loginId, [FromForm] string password, [FromForm] string? returnUrl) =>
        {
            // 1. 아이디/비밀번호 검증 (쿠키 발급 전에 반드시 서버에서 검증)
            var result = await userService.ValidateLoginAsync(loginId, password);
            if (!result.IsSuccess || result.Data is null)
            {
                return Results.Redirect(BuildLoginUrl("invalid", returnUrl));
            }

            var user = result.Data;
            var sessionId = Guid.NewGuid();
            var ipAddress = httpcontext.Connection.RemoteIpAddress?.ToString();

            // 2. 쿠키 생성
            var principal = AuthClaims.CreatePrincipal(user.UserId, user.Name, user.GradeCode, user.Email, sessionId);
            await httpcontext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            // 3. UserSession DB 저장 + 마지막 로그인 기록
            await using var db = dbFactory.CreateDbContext();
            db.UserSessions.Add(new UserSession
            {
                SessionId      = sessionId,
                UserId         = user.UserId,
                RefreshTokenHash = string.Empty,
                DeviceInfo     = httpcontext.Request.Headers["User-Agent"].ToString(),
                IpAddress      = ipAddress,
                IssuedAt       = DateTime.UtcNow,
                ExpiresAt      = DateTime.UtcNow.AddDays(7),
            });

            var userEntity = await db.Users.FindAsync(user.UserId);
            if (userEntity is not null)
            {
                userEntity.LastLoginAt = DateTime.Now;
                userEntity.LastLoginIp = ipAddress;
            }
            await db.SaveChangesAsync();

            // 4. 로그인 전 페이지로 이동 (외부 URL 이동 방지를 위해 로컬 경로만 허용)
            return Results.Redirect(IsLocalUrl(returnUrl) ? returnUrl! : "/my/visits");
        }).RequireRateLimiting(LoginRateLimitPolicy);

        // 로그아웃 Minimal API (POST + 안티포저리 토큰으로 외부 사이트의 강제 로그아웃 방지)
        app.MapPost("/auth/signout", async (HttpContext httpcontext,
            IAntiforgery antiforgery,
            IDbContextFactory<AppDbContext> dbFactory) =>
        {
            // 폼 바인딩 파라미터가 없으므로 안티포저리 토큰을 직접 검증
            if (!await antiforgery.IsRequestValidAsync(httpcontext))
            {
                return Results.BadRequest();
            }

            // 무활동 자동 로그아웃 여부 (idle-logout.js에서 reason=idle 전송)
            var isIdle = httpcontext.Request.Form["reason"] == "idle";

            // 쿠키에서 SessionId 추출
            var sessionIdStr = httpcontext.User.FindFirst(AuthClaims.SessionId)?.Value;

            if (Guid.TryParse(sessionIdStr, out var sessionId))
            {
                await using var db = dbFactory.CreateDbContext();
                var session = await db.UserSessions.FindAsync(sessionId);
                if (session is not null)
                {
                    session.RevokedAt    = DateTime.UtcNow;
                    session.RevokeReason = isIdle ? "IDLE_TIMEOUT" : "USER_LOGOUT";
                    await db.SaveChangesAsync();
                }
            }

            await httpcontext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            // 자동 로그아웃은 로그인 페이지에서 사유 안내
            return Results.Redirect(isIdle ? "/login?error=idle" : "/");
        });
    }

    /// <summary>로그인 실패 시 이동할 로그인 페이지 URL 생성</summary>
    public static string BuildLoginUrl(string error, string? returnUrl)
    {
        var url = $"/login?error={error}";
        if (IsLocalUrl(returnUrl))
            url += $"&returnUrl={Uri.EscapeDataString(returnUrl!)}";

        return url;
    }

    /// <summary>같은 사이트 내부 경로인지 확인 ("//", "/\" 로 시작하는 외부 주소 차단)</summary>
    private static bool IsLocalUrl(string? url)
    {
        return !string.IsNullOrEmpty(url)
               && url.StartsWith('/')
               && !url.StartsWith("//")
               && !url.StartsWith("/\\");
    }
}
