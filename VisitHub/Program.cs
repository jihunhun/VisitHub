using System.Security.Claims;
using CryptoManager.Cryptography.Interfaces;
using CryptoManager.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using VisitHub.Auth;
using VisitHub.Components;
using VisitHub.Domains.Users;
using VisitHub.Infrastructure.Data;
using VisitHub.Infrastructure.Data.BaseRepositoris;
using VisitHub.Infrastructure.Data.Entities;
using VisitHub.Infrastructure.Data.UnitOfWork;
using VisitHub.Services.Mock;
using Resend;
using VisitHub.Domains.Email;

var builder = WebApplication.CreateBuilder(args);

// 암호화 패키지(CryptoManger 설정)
builder.Services.AddCryptoManager(builder.Configuration["CryptoSettings:Key"]!);

// Blazor Server + 인터랙티브 서버 렌더링 활성화
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// EF Core: DB 연결
builder.Services.AddDbContextFactory<AppDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default"));
});

// RESEND 패키지 등록
builder.Services.AddOptions();
builder.Services.AddHttpClient<ResendClient>();
builder.Services.Configure<ResendClientOptions>( o =>
{
    o.ApiToken = builder.Configuration["Resend:ApiToken"]!;
} );

// 기존 도메인 서비스 
builder.Services.AddTransient<IUnitOfWork, UnitOfWork>();
builder.Services.AddTransient<IUserService, UserService>();
builder.Services.AddTransient<IResend, ResendClient>();
builder.Services.AddTransient<IEmailService, EmailService>();

// ─── 인증/인가 ────────────────────────────────────────────────────────────────
// Cookie 인증 스키마 등록 (실제 배포 시 Cookie 기반으로 전환)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.LogoutPath = "/auth/signout";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

// Blazor의 CascadingAuthenticationState 사용을 위해 필요
// AuthorizeView, [Authorize] 어트리뷰트 모두 이 서비스 기반으로 동작
builder.Services.AddCascadingAuthenticationState();

// Cookie 인증 상태 프로바이더 (로그인 상태 관리)
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CookieAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp =>
    sp.GetRequiredService<CookieAuthStateProvider>()); 

// ─── Mock 서비스 ───────────────────────────────────────────────────────────────
// 백엔드 미완성 단계에서 정적 in-memory 데이터로 UI 동작 확인
// 실제 DB 연동 시 각 인터페이스의 실제 구현체로 교체
builder.Services.AddScoped<IMockAuthService, MockAuthService>();
builder.Services.AddScoped<IMockVisitService, MockVisitService>();
builder.Services.AddScoped<IMockUserManageService, MockUserManageService>();
builder.Services.AddScoped<IMockApprovalService, MockApprovalService>();

var app = builder.Build();

// HTTP 파이프라인 구성
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Error");
app.UseHttpsRedirection();

// 인증/인가 미들웨어 (UseRouting 이후, UseEndpoints 이전에 위치해야 함)
app.UseAuthentication();
app.UseAuthorization();

// 쿠키 생성 Minimal API
app.MapGet("/auth/signin", async (HttpContext httpcontext, int userId, string name, string gradeCode, string email) =>
{
    var claims = new List<Claim>
    {
        new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
        new Claim(ClaimTypes.Name, name),
        new Claim(ClaimTypes.Role, gradeCode),
        new Claim(ClaimTypes.Email, email),
        new Claim("GradeCode", gradeCode),
    };
    
    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    var principal = new ClaimsPrincipal(identity);

    await httpcontext.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        principal
    );
    
    return Results.Redirect("/my/visits");
});

// 쿠키 삭제 Minimal API
app.MapGet("/auth/signout", async (HttpContext httpcontext) =>
{
    await httpcontext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/Home");
});

using var scope = app.Services.CreateScope();
var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
var hashProvider = scope.ServiceProvider.GetRequiredService<IHashProvider>();

if (!db.Users.Any())
{
    db.Users.Add(new User
    {
        LoginId = "admin",
        PasswordHash = hashProvider.ComputeHash("admin"),
        Name = "시스템관리자",
        GradeId = 1,
        IsActive = true,
        InsertDate = DateTime.Now
    });
    await db.SaveChangesAsync();
}

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
