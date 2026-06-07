using CryptoManager.Cryptography.Interfaces;
using Microsoft.EntityFrameworkCore;
using VisitHub.Infrastructure.Data.Entities;
using VisitHub.Infrastructure.Data.UnitOfWork;
using VisitHub.Models;

namespace VisitHub.Domains.Users;

public class UserService : IUserService
{
    private readonly IUnitOfWork _db;
    private readonly IHashProvider _hashProvider;

    public UserService(IUnitOfWork db,  IHashProvider hashProvider)
    {
        _db = db;
        _hashProvider = hashProvider;
    }

    public async Task RegisterUserAsync(User user)
    {
        await _db.Users.AddAsync(user);
        await _db.SaveChangesAsync();
    }
    
    /// <summary>
    /// 로그인 정보 검증
    /// </summary>
    /// <param name="loginId"></param>
    /// <param name="password"></param>
    /// <returns></returns>
    public async Task<LoginResult> ValidateLoginAsync(string loginId, string password)
    {
        // 유저 정보 조회
        User? user = await _db.Users.Query()
            .Include(u => u.Grade)
            .Where(u => u.LoginId == loginId && u.IsActive)
            .FirstOrDefaultAsync();

        if (user is null)
        {
            return new LoginResult
            {
                IsSuccess = false,
                ErrorMessage = "아이디 또는 비밀번호가 올바르지 않습니다."
            };
        }

        if (!_hashProvider.VerifyHash(password,  user.PasswordHash ?? string.Empty))
        {
            return new LoginResult
            {
                IsSuccess = false,
                ErrorMessage = "아이디 또는 비밀번호가 올바르지 않습니다."
            };
        }

        return new LoginResult
        {
            IsSuccess = true,
            User = new UserDto
            {
                UserId       = user.UserId,
                LoginId      = user.LoginId ?? string.Empty,
                Name         = user.Name,
                Email        = user.Email ?? string.Empty,
                Mobile       = user.Mobile,
                GradeCode    = user.Grade?.GradeCode ?? "USER",
                GradeName    = user.Grade?.GradeName ?? "일반 유저",
                EmailVerified = user.EmailVerified,
                IsActive     = user.IsActive,
                LastLoginAt  = user.LastLoginAt,
                InsertDate   = user.InsertDate,
                BirthDate    = user.BirthDate
            }
        };
    }
}