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
    
    /// <summary>
    /// 로그인 ID 중복 여부
    /// </summary>
    /// <param name="loginId"></param>
    /// <returns></returns>
    public async Task<bool> IsLoginIdDuplicateAsync(string loginId)
    {
        var exists = await _db.Users.Query()
            .AnyAsync(u => u.LoginId == loginId);
        
        return exists;
    }

    /// <summary>
    /// 이메일 중복 여부
    /// </summary>
    /// <param name="email"></param>
    /// <returns></returns>
    public async Task<bool> IsEmailDuplicateAsync(string email)
    {
        var exists = await _db.Users.Query()
            .AnyAsync(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
        
        return exists;
    }
    
    /// <summary>
    /// 회원 가입 (일반 유저)
    /// </summary>
    /// <param name="model"></param>
    /// <returns></returns>
    public async Task<bool> SignupAsync(SignupModel model)
    {
        try
        {
            // USER 코드의 gradeID 조회
            var grade = await _db.Grades.Query()
                .FirstOrDefaultAsync(g => g.GradeCode == "USER");

            var newUser = new User
            {
                LoginId = model.LoginId,
                PasswordHash = _hashProvider.ComputeHash(model.Password),
                Name = model.Name,
                Email = model.Email,
                Mobile = model.Mobile,
                GradeId = grade?.GradeId ?? 1,
                EmailVerified = model.EmailVerified,
                IsActive = true,
                InsertDate = DateTime.Now,
                BirthDate = model.BirthDate
            };

            await _db.Users.AddAsync(newUser);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("회원가입 처리 중 오류가 발생했습니다.", ex);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("회원가입 중 알 수 없는 오류가 발생했습니다.", ex);
        }
    }

    /// <summary>
    /// 이메일로 유저 로그인 ID 조회
    /// </summary>
    /// <param name="email"></param>
    /// <returns></returns>
    public async Task<string?> FindLoginID(string email)
    {
        var loginId = await _db.Users.Query()
            .Where(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase))
            .Select(u => u.LoginId)
            .FirstOrDefaultAsync();
        
        return loginId ?? string.Empty;
    }

    /// <summary>
    /// 유저 패스워드 변경
    /// </summary>
    /// <param name="email"></param>
    /// <param name="password"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    public async Task UpdateUserPassword(string email, string password)
    {
        try
        {
            var user = await _db.Users.Query()
                .FirstOrDefaultAsync(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));

            if (user is null)
            {
                throw new InvalidOperationException("해당 이메일로 가입된 계정이 없습니다.");
            }
            
            user.PasswordHash = _hashProvider.ComputeHash(password);
            user.PasswordChangeDate = DateTime.Now;

            _db.Users.Update(user);
            await _db.SaveChangesAsync();
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("비밀번호 변경 중 오류가 발생했습니다.", ex);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("비밀번호 변경 중 알 수 없는 오류가 발생했습니다.", ex);
        }
    }
}