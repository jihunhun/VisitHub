using VisitHub.Models;

namespace VisitHub.Domains.Users;

public interface IUserService
{
    /// <summary>아이디/비밀번호 검증 후 로그인 결과 반환</summary>
    Task<ApiResponse<UserDto>> ValidateLoginAsync(string loginId, string password);
    
    /// <summary>아이디 중복 여부 확인</summary>
    Task<bool> IsLoginIdDuplicateAsync(string loginId);

    /// <summary>이메일 중복 여부 확인</summary>
    Task<bool> IsEmailDuplicateAsync(string email);
    
    /// <summary>회원가입 처리 (일반 유저)</summary>
    Task<ApiResponse> SignupAsync(SignupModel model);

    /// <summary>이메일로 로그인 ID 조회</summary>
    Task<string?> FindLoginId(string email);

    /// <summary>유저 패스워드 변경</summary>
    Task<ApiResponse> UpdateUserPassword(string email, string password);

    /// <summary>내 정보 수정 (이름, 연락처)</summary>
    Task<ApiResponse> UpdateProfileAsync(int userId, string name, string? mobile);

    /// <summary>내 비밀번호 변경 (현재 비밀번호 확인 후 변경, 현재 세션 외 로그인 세션 폐기)</summary>
    Task<ApiResponse> ChangePasswordAsync(int userId, string currentPassword, string newPassword, Guid? currentSessionId);

    /// <summary>
    /// 이메일 등록/변경/인증 (새 이메일 인증 완료 후 호출)
    /// 이메일이 없거나 미인증인 계정은 현재 비밀번호가 맞아야 처리된다.
    /// </summary>
    Task<ApiResponse> ChangeEmailAsync(int userId, string newEmail, string? currentPassword = null);

    /// <summary>현재 비밀번호 확인 (미인증 계정의 이메일 등록 전 확인용)</summary>
    Task<bool> VerifyPasswordAsync(int userId, string password);

    /// <summary>유저 조회</summary>
    Task<List<UserDto>> GetAllUsersAsync(string? keyword = null, bool adminOnly = false);

    /// <summary>특정 유저 조회</summary>
    Task<UserDto?> GetUserByIdAsync(int userId);

    /// <summary>유저 등급 변경</summary>
    Task<ApiResponse> ChangeGradeAsync(int userId, string newGradeCode);

    /// <summary>유저 상태 변경</summary>
    Task<ApiResponse> ToggleActiveAsync(int userId);
    
    /// <summary>비밀번호 초기화</summary>
    Task<ApiResponse> ResetPasswordAsync(int userId);

    /// <summary>어드민 단일 유저 생성 (이메일 인증 불필요)</summary>
    Task<ApiResponse> AdminCreateUserAsync(AdminCreateUserModel model);

    /// <summary>어드민 일괄 유저 생성, 성공/실패 카운트 반환</summary>
    Task<(int success, int fail)> AdminBulkCreateUsersAsync(IEnumerable<AdminCreateUserModel> models);
}