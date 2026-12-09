using System.Security.Claims;
using System.Threading.RateLimiting;
using CryptoManager.Cryptography.Interfaces;
using CryptoManager.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using VisitHub.Auth;
using VisitHub.Components;
using VisitHub.Domains.Users;
using VisitHub.Infrastructure.Data;
using VisitHub.Infrastructure.Data.BaseRepositoris;
using VisitHub.Infrastructure.Data.Entities;
using VisitHub.Infrastructure.Data.UnitOfWork;
using Resend;
using VisitHub.Domains.ApprovalLines;
using VisitHub.Domains.Email;
using VisitHub.Domains.Visit;
using VisitHub.Endpoints;
using VisitHub.Infrastructure.Helpers;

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

// 앱 설정 (메일 발신자, 기본 비밀번호 - 값이 비어 있으면 시작 시 실패)
builder.Services.AddAppOptions();

// 기존 도메인 서비스
builder.Services.AddTransient<IUnitOfWork, UnitOfWork>();
builder.Services.AddTransient<IUserService, UserService>();
builder.Services.AddTransient<IResend, ResendClient>();
builder.Services.AddTransient<IEmailService, EmailService>();
builder.Services.AddTransient<IApprovalLineService, ApprovalLineService>();
builder.Services.AddTransient<IVisitService,  VisitService>();

// 알림 메일 백그라운드 발송 (EmailOutbox의 QUEUED 메일을 주기적으로 발송)
builder.Services.AddHostedService<EmailOutboxWorker>();

// ─── 인증/인가 ────────────────────────────────────────────────────────────────
// Cookie 인증 스키마 등록 (실제 배포 시 Cookie 기반으로 전환)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.LogoutPath = "/auth/signout";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;

        // 쿠키 보안 옵션: JS 접근 차단, 외부 사이트 요청 시 쿠키 미전송, 운영 환경은 HTTPS 전용
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;

        // 요청마다 세션 폐기/계정 비활성화 확인, 사용자 정보 변경 시 클레임 갱신
        options.Events.OnValidatePrincipal = UserSessionValidator.ValidatePrincipalAsync;
    });

builder.Services.AddAuthorization();

// 세션 유효성 검증 (쿠키 인증 이벤트 + Blazor 회로 재검증에서 사용)
builder.Services.AddScoped<UserSessionValidator>();

// ─── 로그인 요청 제한 ─────────────────────────────────────────────────────────
// IP당 1분에 5회까지 로그인 요청 허용, 초과 시 로그인 페이지로 이동
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy(AuthEndpoints.LoginRateLimitPolicy, httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.OnRejected = (context, _) =>
    {
        context.HttpContext.Response.Redirect(AuthEndpoints.BuildLoginUrl("too-many-requests", null));
        return ValueTask.CompletedTask;
    };
});

// Blazor의 CascadingAuthenticationState 사용을 위해 필요
// AuthorizeView, [Authorize] 어트리뷰트 모두 이 서비스 기반으로 동작
builder.Services.AddCascadingAuthenticationState();

// Cookie 인증 상태 프로바이더 (로그인 상태 관리 + 회로 접속 중 주기적 세션 재검증)
builder.Services.AddScoped<CookieAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp =>
    sp.GetRequiredService<CookieAuthStateProvider>());

// 비회원 이메일 인증 상태 (회로 단위 유지, 쿠키 미사용)
builder.Services.AddScoped<GuestAccessState>();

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
app.UseRateLimiter();

app.MapAuthEndpoints();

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
