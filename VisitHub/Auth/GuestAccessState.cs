namespace VisitHub.Auth;

/// <summary>
/// 비회원 이메일 인증 상태.
/// Scoped(SignalR 회로 단위)로 등록되어 같은 회로 안에서 페이지 이동 시 유지되며,
/// 새로고침/새 탭에서는 초기화되어 다시 이메일 인증이 필요하다.
/// 인증 후 유효 시간(30분)이 지나면 자동으로 만료된다.
/// </summary>
public class GuestAccessState
{
    /// <summary>인증 유효 시간</summary>
    public static readonly TimeSpan ExpireTimeSpan = TimeSpan.FromMinutes(30);

    private string? _verifiedEmail;
    private DateTime? _verifiedAt;

    /// <summary>인증된 비회원 이메일 (미인증 또는 만료 시 null)</summary>
    public string? VerifiedEmail => IsVerified ? _verifiedEmail : null;

    /// <summary>비회원 이메일 인증 여부 (유효 시간 경과 시 false)</summary>
    public bool IsVerified =>
        !string.IsNullOrEmpty(_verifiedEmail)
        && _verifiedAt.HasValue
        && DateTime.UtcNow - _verifiedAt.Value < ExpireTimeSpan;

    /// <summary>
    /// 이메일 인증 완료 처리.
    /// EmailVerificationBox의 인증 성공 콜백에서만 호출한다.
    /// </summary>
    public void SetVerified(string email)
    {
        _verifiedEmail = email;
        _verifiedAt = DateTime.UtcNow;
    }

    /// <summary>인증 해제 (다른 이메일로 인증 시 사용)</summary>
    public void Clear()
    {
        _verifiedEmail = null;
        _verifiedAt = null;
    }

    /// <summary>인증된 이메일과 신청 건의 비회원 이메일이 일치하는지 확인</summary>
    public bool CanAccess(string? guestEmail)
    {
        return IsVerified && string.Equals(_verifiedEmail, guestEmail, StringComparison.OrdinalIgnoreCase);
    }
}
