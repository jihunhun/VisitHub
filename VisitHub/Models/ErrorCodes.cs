namespace VisitHub.Models;

/// <summary>
/// 서비스 결과(ApiResponse) 에러코드.
/// 4자리 숫자 문자열이며 앞자리로 구분한다.
/// 0: 성공 / 1: 공통 / 2: 사용자 / 3: 방문(예약) / 4: 결재라인(예약) / 5: 이메일 / 9: 시스템
/// </summary>
public static class ErrorCodes
{
    /// <summary>성공</summary>
    public const string Success = "0000";

    #region 공통 (1xxx)

    /// <summary>입력값 오류 (연락처 형식, 방문 일시 등)</summary>
    public const string InvalidInput = "1001";

    /// <summary>대상 없음</summary>
    public const string NotFound = "1002";

    /// <summary>현재 상태 또는 권한에서 처리할 수 없음</summary>
    public const string InvalidState = "1003";

    #endregion

    #region 사용자 (2xxx)

    /// <summary>로그인 실패 (아이디 또는 비밀번호 불일치)</summary>
    public const string LoginFailed = "2001";

    /// <summary>현재 비밀번호 불일치</summary>
    public const string PasswordMismatch = "2002";

    /// <summary>이메일 중복</summary>
    public const string DuplicateEmail = "2003";

    /// <summary>비활성화된 계정</summary>
    public const string InactiveUser = "2004";

    #endregion

    #region 이메일 (5xxx)

    /// <summary>이메일 발송 실패</summary>
    public const string EmailSendFailed = "5001";

    #endregion

    #region 시스템 (9xxx)

    /// <summary>DB 저장 오류</summary>
    public const string DatabaseError = "9001";

    /// <summary>알 수 없는 오류</summary>
    public const string UnknownError = "9999";

    #endregion
}
