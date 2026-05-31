using VisitHub.Models;

namespace VisitHub.Services.Mock;

/// <summary>인증 관련 Mock 서비스 인터페이스</summary>
public interface IMockAuthService
{
    /// <summary>아이디/비밀번호 검증 후 로그인 결과 반환</summary>
    Task<LoginResult> ValidateLoginAsync(string loginId, string password);

    /// <summary>아이디 중복 여부 확인</summary>
    Task<bool> IsLoginIdDuplicateAsync(string loginId);

    /// <summary>이메일 중복 여부 확인</summary>
    Task<bool> IsEmailDuplicateAsync(string email);

    /// <summary>회원가입 처리 (Mock: 메모리 내 추가)</summary>
    Task<bool> SignupAsync(SignupModel model);
}
