using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;

namespace VisitHub.Auth;

/// <summary>
/// 쿠키 기반 Blazor 인증 상태 프로바이더.
/// 회로 시작 시 쿠키의 사용자 정보로 인증 상태가 설정되며,
/// 회로가 유지되는 동안 주기적으로 세션을 재검증해 로그아웃/비활성화/등급 변경을 반영한다.
/// (쿠키는 HTTP 요청에서만 검증되므로, 접속 중인 회로는 이 재검증으로 처리)
/// </summary>
public class CookieAuthStateProvider : RevalidatingServerAuthenticationStateProvider
{
    private readonly IServiceScopeFactory _scopeFactory;

    public CookieAuthStateProvider(ILoggerFactory loggerFactory, IServiceScopeFactory scopeFactory)
        : base(loggerFactory)
    {
        _scopeFactory = scopeFactory;
    }

    /// <summary>
    /// 재검증 주기 (세션 폐기/비밀번호 초기화/계정 비활성화가 열린 화면에 반영되기까지 최대 대기 시간)
    /// 회로마다 주기적으로 가벼운 DB 조회 2개(세션, 사용자)가 실행된다.
    /// </summary>
    protected override TimeSpan RevalidationInterval => TimeSpan.FromSeconds(10);

    /// <summary>
    /// 세션이 무효하거나 등급이 바뀐 경우 false 반환 → 회로의 인증 상태가 비로그인으로 전환된다.
    /// (등급이 바뀌면 메뉴/권한이 달라지므로 다시 로그인하도록 유도)
    /// </summary>
    protected override async Task<bool> ValidateAuthenticationStateAsync(
        AuthenticationState authenticationState, CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var validator = scope.ServiceProvider.GetRequiredService<UserSessionValidator>();

        var user = await validator.GetValidUserAsync(authenticationState.User, cancellationToken);
        if (user is null) return false;

        return authenticationState.User.FindFirst(AuthClaims.GradeCode)?.Value == user.Grade.GradeCode;
    }
}
