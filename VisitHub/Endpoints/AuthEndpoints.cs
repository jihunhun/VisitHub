using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using VisitHub.Infrastructure.Data;
using VisitHub.Infrastructure.Data.Entities;

namespace VisitHub.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    { 
        // 쿠키 생성 Minimal API
        app.MapGet("/auth/signin", async (HttpContext httpcontext,
            IDbContextFactory<AppDbContext>  dbFactory,
            int userId, string name, string gradeCode, string email) =>
        {
            var sessionId = Guid.NewGuid();
    
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Name, name),
                new Claim(ClaimTypes.Role, gradeCode),
                new Claim(ClaimTypes.Email, email),
                new Claim("GradeCode", gradeCode),
                new Claim("SessionId", sessionId.ToString()),
            };
    
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
    
            await httpcontext.SignInAsync(
             CookieAuthenticationDefaults.AuthenticationScheme,
                principal
            );
    
            // UserSession DB 저장
            await using var db = dbFactory.CreateDbContext();
            db.UserSessions.Add(new UserSession
            {
                SessionId      = sessionId,
                UserId         = userId,
                RefreshTokenHash = string.Empty,
                DeviceInfo     = httpcontext.Request.Headers["User-Agent"].ToString(),
                IpAddress      = httpcontext.Connection.RemoteIpAddress?.ToString(),
                IssuedAt       = DateTime.UtcNow,
                ExpiresAt      = DateTime.UtcNow.AddDays(7),
            });
            await db.SaveChangesAsync();
        
            return Results.Redirect("/my/visits");
        });

        // 쿠키 삭제 Minimal API
        app.MapGet("/auth/signout", async (HttpContext httpcontext, IDbContextFactory<AppDbContext> dbFactory) =>
        {
            // 쿠키에서 SessionId 추출
            var sessionIdStr = httpcontext.User.FindFirst("SessionId")?.Value;
        
            if (Guid.TryParse(sessionIdStr, out var sessionId))
            {
                await using var db = dbFactory.CreateDbContext();
                var session = await db.UserSessions.FindAsync(sessionId);
                if (session is not null)
                {
                    session.RevokedAt    = DateTime.UtcNow;
                    session.RevokeReason = "USER_LOGOUT";
                    await db.SaveChangesAsync();
                }
            }
        
            await httpcontext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Redirect("/");
        });
    }
}