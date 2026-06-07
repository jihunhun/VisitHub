using VisitHub.Infrastructure.Data.Entities;
using VisitHub.Models;

namespace VisitHub.Domains.Users;

public interface IUserService
{
    Task RegisterUserAsync(User user);
    /// <summary>아이디/비밀번호 검증 후 로그인 결과 반환</summary>
    Task<LoginResult> ValidateLoginAsync(string loginId, string password);
}