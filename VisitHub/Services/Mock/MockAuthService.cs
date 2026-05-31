using VisitHub.Models;

namespace VisitHub.Services.Mock;

/// <summary>
/// 인증 Mock 서비스.
/// 정적 테스트 계정으로 로그인을 시뮬레이션한다.
/// 실제 배포 시 DB 연동 AuthService로 교체한다.
/// 
/// 테스트 계정:
///   system / 1234 → SYSTEM_ADMIN
///   admin  / 1234 → ADMIN
///   user   / 1234 → USER
/// </summary>
public class MockAuthService : IMockAuthService
{
    // 정적 사용자 목록 (MockUserManageService와 공유)
    private static readonly List<UserDto> _users = MockDatabase.Users;

    public Task<LoginResult> ValidateLoginAsync(string loginId, string password)
    {
        // Mock: 비밀번호는 모두 "1234"로 고정
        var user = _users.FirstOrDefault(u =>
            u.LoginId == loginId && u.IsActive);

        if (user == null)
        {
            return Task.FromResult(new LoginResult
            {
                IsSuccess = false,
                ErrorMessage = "아이디 또는 비밀번호가 올바르지 않습니다."
            });
        }

        if (password != "1234")
        {
            return Task.FromResult(new LoginResult
            {
                IsSuccess = false,
                ErrorMessage = "아이디 또는 비밀번호가 올바르지 않습니다."
            });
        }

        return Task.FromResult(new LoginResult
        {
            IsSuccess = true,
            User = user
        });
    }

    public Task<bool> IsLoginIdDuplicateAsync(string loginId)
    {
        var exists = _users.Any(u => u.LoginId == loginId);
        return Task.FromResult(exists);
    }

    public Task<bool> IsEmailDuplicateAsync(string email)
    {
        var exists = _users.Any(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(exists);
    }

    public Task<bool> SignupAsync(SignupModel model)
    {
        // Mock: 메모리에 사용자 추가 (앱 재시작 시 초기화됨)
        var newUser = new UserDto
        {
            UserId = _users.Max(u => u.UserId) + 1,
            LoginId = model.LoginId,
            Name = model.Name,
            Email = model.Email,
            Mobile = model.Mobile,
            GradeCode = "USER",
            GradeName = "일반 유저",
            EmailVerified = true,
            IsActive = true,
            InsertDate = DateTime.Now,
            BirthDate = model.BirthDate
        };

        _users.Add(newUser);
        return Task.FromResult(true);
    }
}
