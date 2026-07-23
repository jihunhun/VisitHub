namespace VisitHub.Domains.Email;

public enum EmailPurposeCode
{
    Signup, // 회원가입
    FindId, // ID 찾기
    PasswordReset, // PW 찾기
    GuestAccess, // 비회원 인증
    ProfileUpdate, // 프로필 업데이트
    EmailChange // 이메일 변경
}