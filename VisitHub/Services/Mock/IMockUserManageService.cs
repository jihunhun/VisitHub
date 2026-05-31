using VisitHub.Models;

namespace VisitHub.Services.Mock;

/// <summary>유저 관리 Mock 서비스 인터페이스 (SYSTEM_ADMIN 전용)</summary>
public interface IMockUserManageService
{
    /// <summary>전체 사용자 목록 조회</summary>
    Task<List<UserDto>> GetAllUsersAsync(string? keyword = null);

    /// <summary>특정 사용자 조회</summary>
    Task<UserDto?> GetUserByIdAsync(int userId);

    /// <summary>등급 변경 (ADMIN ↔ USER)</summary>
    Task<bool> ChangeGradeAsync(int userId, string newGradeCode);

    /// <summary>활성/비활성 전환</summary>
    Task<bool> ToggleActiveAsync(int userId);

    /// <summary>비밀번호 초기화 (Mock: "1234"로 리셋)</summary>
    Task<bool> ResetPasswordAsync(int userId);

    /// <summary>ADMIN 이상 활성 사용자 목록 (결재라인 후보)</summary>
    Task<List<UserDto>> GetAdminCandidatesAsync();
}
