using VisitHub.Infrastructure.Data.Entities;
using VisitHub.Models;

namespace VisitHub.Domains.Users;

public interface IUserService
{
    /// <summary>아이디/비밀번호 검증 후 로그인 결과 반환</summary>
    Task<LoginResult> ValidateLoginAsync(string loginId, string password);
    
    /// <summary>아이디 중복 여부 확인</summary>
    Task<bool> IsLoginIdDuplicateAsync(string loginId);

    /// <summary>이메일 중복 여부 확인</summary>
    Task<bool> IsEmailDuplicateAsync(string email);
    
    /// <summary>회원가입 처리 (일반 유저)</summary>
    Task<bool> SignupAsync(SignupModel model);

    /// <summary>이메일로 로그인 ID 조회</summary>
    Task<string?> FindLoginId(string email);

    /// <summary>유저 패스워드 변경</summary>
    Task UpdateUserPassword(string email, string password);

    /// <summary>유저 조회</summary>
    Task<List<User>> GetAllUsersAsync(string? keyword = null, bool adminOnly = false);

    /// <summary>특정 유저 조회</summary>
    Task<User?> GetUserByIdAsync(int userId);

    /// <summary>유저 등급 변경</summary>
    Task<bool> ChangeGradeAsync(int userId, string newGradeCode);

    /// <summary>유저 상태 변경</summary>
    Task<bool> ToggleActiveAsync(int userId);
    
    /// <summary>비밀번호 초기화</summary>
    Task<bool> ResetPasswordAsync(int userId);

    /// <summary>어드민 단일 유저 생성 (이메일 인증 불필요)</summary>
    Task<bool> AdminCreateUserAsync(AdminCreateUserModel model);

    /// <summary>어드민 일괄 유저 생성, 성공/실패 카운트 반환</summary>
    Task<(int success, int fail)> AdminBulkCreateUsersAsync(IEnumerable<AdminCreateUserModel> models);
}