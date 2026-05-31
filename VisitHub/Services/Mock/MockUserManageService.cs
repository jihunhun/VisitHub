using VisitHub.Models;

namespace VisitHub.Services.Mock;

/// <summary>유저 관리 Mock 서비스 구현체</summary>
public class MockUserManageService : IMockUserManageService
{
    private static List<UserDto> Users => MockDatabase.Users;

    public Task<List<UserDto>> GetAllUsersAsync(string? keyword = null)
    {
        var query = Users.AsEnumerable();

        if (!string.IsNullOrEmpty(keyword))
        {
            query = query.Where(u =>
                u.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                u.LoginId.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                u.Email.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        }

        return Task.FromResult(query.ToList());
    }

    public Task<UserDto?> GetUserByIdAsync(int userId)
    {
        return Task.FromResult(Users.FirstOrDefault(u => u.UserId == userId));
    }

    public Task<bool> ChangeGradeAsync(int userId, string newGradeCode)
    {
        var user = Users.FirstOrDefault(u => u.UserId == userId);
        if (user == null) return Task.FromResult(false);

        user.GradeCode = newGradeCode;
        user.GradeName = newGradeCode switch
        {
            "SYSTEM_ADMIN" => "최고 관리자",
            "ADMIN" => "관리자",
            _ => "일반 유저"
        };
        return Task.FromResult(true);
    }

    public Task<bool> ToggleActiveAsync(int userId)
    {
        var user = Users.FirstOrDefault(u => u.UserId == userId);
        if (user == null) return Task.FromResult(false);

        user.IsActive = !user.IsActive;
        return Task.FromResult(true);
    }

    public Task<bool> ResetPasswordAsync(int userId)
    {
        // Mock: 항상 성공 (실제로는 "1234"로 해시 변경)
        var user = Users.FirstOrDefault(u => u.UserId == userId);
        return Task.FromResult(user != null);
    }

    public Task<List<UserDto>> GetAdminCandidatesAsync()
    {
        var candidates = Users
            .Where(u => u.IsActive && u.GradeCode is "ADMIN" or "SYSTEM_ADMIN")
            .ToList();
        return Task.FromResult(candidates);
    }
}
