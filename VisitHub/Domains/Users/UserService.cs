using CryptoManager.Cryptography.Interfaces;
using Microsoft.EntityFrameworkCore;
using VisitHub.Infrastructure.Data.Entities;
using VisitHub.Infrastructure.Data.UnitOfWork;
using VisitHub.Infrastructure.Helpers;
using VisitHub.Models;

namespace VisitHub.Domains.Users;

public class UserService : IUserService
{
    #region 의존성 주입
    
    private readonly IUnitOfWork _db;
    private readonly IHashProvider _hashProvider;

    public UserService(IUnitOfWork db,  IHashProvider hashProvider)
    {
        _db = db;
        _hashProvider = hashProvider;
    }
    
    #endregion

    #region 로그인
    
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
            User = ToUserDto(user)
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
            .AnyAsync(u => u.Email == email);
        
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
                Mobile = PhoneNumber.Normalize(model.Mobile),   // 000-0000-0000 형식 통일 (잘못된 번호는 예외)
                GradeId = grade?.GradeId ?? 1,
                EmailVerified = model.EmailVerified,
                IsActive = true,
                InsertDate = DateTime.UtcNow,
                BirthDate = model.BirthDate
            };

            await _db.Users.AddAsync(newUser);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (InvalidOperationException)
        {
            // 입력값 오류(연락처 형식 등)는 메시지 그대로 전달
            throw;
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
    public async Task<string?> FindLoginId(string email)
    {
        var loginId = await _db.Users.Query()
            .Where(u => u.Email == email)
            .Select(u => u.LoginId)
            .FirstOrDefaultAsync();
        
        return loginId;
    }

    /// <summary>
    /// 유저 패스워드 변경 (비밀번호 찾기 재설정)
    /// 비밀번호가 바뀌었으므로 해당 계정의 모든 로그인 세션을 폐기한다.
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
                .FirstOrDefaultAsync(u => u.Email == email);

            if (user is null)
            {
                throw new InvalidOperationException("해당 이메일로 가입된 계정이 없습니다.");
            }

            if (!user.IsActive)
            {
                throw new InvalidOperationException("비활성화된 계정입니다. 관리자에게 문의하세요.");
            }

            user.PasswordHash = _hashProvider.ComputeHash(password);
            user.PasswordChangeDate = DateTime.Now;

            _db.Users.Update(user);

            // 로그인된 모든 세션 폐기 (비밀번호를 잊은 상태에서의 재설정이므로 유지할 세션 없음)
            await RevokeSessionsAsync(user.UserId, "PASSWORD_RESET");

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
    
    #endregion

    #region 유저 관리
    
    /// <summary>
    /// 유저 조회
    /// </summary>
    /// <param name="keyword"></param>
    /// <param name="adminOnly"></param>
    /// <returns></returns>
    public async Task<List<UserDto>> GetAllUsersAsync(string? keyword = null, bool adminOnly = false)
    {
        var users = _db.Users.Query().Include(u => u.Grade).AsNoTracking().AsQueryable();
        
        if (!string.IsNullOrEmpty(keyword))
        {
            users = users.Where(u =>
                u.Name.Contains(keyword) ||
                (u.LoginId != null && u.LoginId.Contains(keyword)) ||
                (u.Email != null && u.Email.Contains(keyword)));
        }

        if (adminOnly)
        {
            users = users.Where(u => 
                u.IsActive && 
                (u.Grade.GradeCode == "ADMIN" || u.Grade.GradeCode == "SYSTEM_ADMIN"));
        }
        
        return (await users.ToListAsync()).Select(ToUserDto).ToList();
    }
    
    /// <summary>
    /// 특정 유저 조회
    /// </summary>
    /// <param name="userId"></param>
    /// <returns></returns>
    public async Task<UserDto?> GetUserByIdAsync(int userId)
    {
        var user = await _db.Users.Query()
            .Include(u => u.Grade)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserId == userId);

        return user is null ? null : ToUserDto(user);
    }
    
    
    /// <summary>
    /// 유저 등급 변경
    /// </summary>
    /// <param name="userId"></param>
    /// <param name="newGradeCode"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    public async Task<bool> ChangeGradeAsync(int userId, string newGradeCode)
    {
        try
        {
            User? user = await _db.Users.FindAsync(userId);
            if (user is null) return false;

            var gradeId = await _db.Grades.Query()
                .Where(g => g.GradeCode == newGradeCode)
                .Select(g => (int?)g.GradeId)
                .FirstOrDefaultAsync();

            if (gradeId is null) return false;

            user.GradeId = gradeId.Value;
            _db.Users.Update(user);
            await _db.SaveChangesAsync();

            return true;
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("등급 변경 중 오류가 발생했습니다.", ex);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("등급 변경 중 알 수 없는 오류가 발생했습니다.", ex);
        }
    }
    
    /// <summary>
    /// 유저 상태 변경
    /// </summary>
    /// <param name="userId"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    public async Task<bool> ToggleActiveAsync(int userId)
    {
        try
        {
            User? user = await _db.Users.FindAsync(userId);
            if (user is null) return false;

            user.IsActive = !user.IsActive;
            _db.Users.Update(user);
            await _db.SaveChangesAsync();

            return true;
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("상태 변경 중 오류가 발생했습니다.", ex);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("상태 변경 중 알 수 없는 오류가 발생했습니다.", ex);
        }
    }
    
    /// <summary>
    /// 유저 비밀번호 초기화 (관리자)
    /// 계정 탈취 등으로 초기화하는 경우를 고려해 해당 계정의 모든 로그인 세션을 폐기한다.
    /// </summary>
    /// <param name="userId"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    public async Task<bool> ResetPasswordAsync(int userId)
    {
        try
        {
            var user = await _db.Users.FindAsync(userId);
            if (user is null) return false;

            user.PasswordHash = _hashProvider.ComputeHash("1234");
            user.PasswordChangeDate = DateTime.UtcNow;

            _db.Users.Update(user);

            // 모든 기기의 로그인 세션 폐기 (접속 중인 화면은 세션 재검증으로 10초 안에 로그아웃)
            await RevokeSessionsAsync(userId, "ADMIN_PASSWORD_RESET");

            await _db.SaveChangesAsync();
            return true;
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("비밀번호 초기화 중 오류가 발생했습니다.", ex);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("비밀번호 초기화 중 알 수 없는 오류가 발생했습니다.", ex);
        }
    }

    #endregion

    #region 내 정보 수정

    /// <summary>
    /// 내 정보 수정 (이름, 연락처)
    /// 방문 신청의 방문자 정보(Visitor)는 신청 시점 기록이므로 함께 수정하지 않는다.
    /// </summary>
    /// <param name="userId"></param>
    /// <param name="name"></param>
    /// <param name="mobile"></param>
    /// <returns></returns>
    public async Task<bool> UpdateProfileAsync(int userId, string name, string? mobile)
    {
        try
        {
            User? user = await _db.Users.FindAsync(userId);
            if (user is null) return false;

            user.Name = name;
            user.Mobile = PhoneNumber.Normalize(mobile);   // 000-0000-0000 형식 통일 (잘못된 번호는 예외)
            user.UpdateDate = DateTime.Now;

            _db.Users.Update(user);
            await _db.SaveChangesAsync();

            return true;
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("정보 수정 중 오류가 발생했습니다.", ex);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("정보 수정 중 알 수 없는 오류가 발생했습니다.", ex);
        }
    }

    /// <summary>
    /// 내 비밀번호 변경
    /// 현재 비밀번호를 확인한 뒤 변경하고, 다른 기기의 로그인 세션은 모두 폐기한다.
    /// (현재 사용 중인 세션은 유지)
    /// </summary>
    /// <param name="userId"></param>
    /// <param name="currentPassword"></param>
    /// <param name="newPassword"></param>
    /// <param name="currentSessionId"></param>
    /// <returns></returns>
    public async Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword, Guid? currentSessionId)
    {
        try
        {
            User? user = await _db.Users.FindAsync(userId);
            if (user is null) return false;

            if (!_hashProvider.VerifyHash(currentPassword, user.PasswordHash ?? string.Empty))
            {
                throw new InvalidOperationException("현재 비밀번호가 올바르지 않습니다.");
            }

            user.PasswordHash = _hashProvider.ComputeHash(newPassword);
            user.PasswordChangeDate = DateTime.Now;
            user.UpdateDate = DateTime.Now;
            _db.Users.Update(user);

            // 다른 기기의 로그인 세션 폐기
            await RevokeSessionsAsync(userId, "PASSWORD_CHANGED", exceptSessionId: currentSessionId);

            await _db.SaveChangesAsync();

            return true;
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

    /// <summary>
    /// 현재 비밀번호 확인 (미인증 계정이 이메일 인증코드를 받기 전 확인용)
    /// </summary>
    /// <param name="userId"></param>
    /// <param name="password"></param>
    /// <returns></returns>
    public async Task<bool> VerifyPasswordAsync(int userId, string password)
    {
        var user = await _db.Users.Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserId == userId);

        return user is not null && _hashProvider.VerifyHash(password, user.PasswordHash ?? string.Empty);
    }

    /// <summary>
    /// 이메일 등록/변경/인증 (새 이메일 인증 완료 후 호출)
    /// - 인증된 계정: 화면에서 현재 이메일로 본인 확인을 거쳤으므로 비밀번호를 요구하지 않는다.
    /// - 이메일이 없거나 미인증인 계정: 본인 확인 없이 수정 화면에 들어오므로 현재 비밀번호가 맞아야 한다.
    ///   (로그인된 화면을 잠깐 쓴 사람이 이메일을 바꿔 비밀번호 찾기로 계정을 가져가는 것을 방지)
    /// - 미인증 계정이 현재 이메일로 인증하면 인증 상태만 변경된다.
    /// </summary>
    /// <param name="userId"></param>
    /// <param name="newEmail"></param>
    /// <param name="currentPassword"></param>
    /// <returns></returns>
    public async Task<bool> ChangeEmailAsync(int userId, string newEmail, string? currentPassword = null)
    {
        try
        {
            User? user = await _db.Users.FindAsync(userId);
            if (user is null) return false;

            var isVerifiedAccount = user.EmailVerified && !string.IsNullOrEmpty(user.Email);
            if (!isVerifiedAccount && !_hashProvider.VerifyHash(currentPassword ?? string.Empty, user.PasswordHash ?? string.Empty))
            {
                throw new InvalidOperationException("현재 비밀번호가 올바르지 않습니다.");
            }

            var isDuplicate = await _db.Users.Query()
                .AnyAsync(u => u.Email == newEmail && u.UserId != userId);

            if (isDuplicate)
            {
                throw new InvalidOperationException("이미 사용 중인 이메일입니다.");
            }

            user.Email = newEmail;
            user.EmailVerified = true;
            user.UpdateDate = DateTime.Now;

            _db.Users.Update(user);
            await _db.SaveChangesAsync();

            return true;
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("이메일 변경 중 오류가 발생했습니다.", ex);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("이메일 변경 중 알 수 없는 오류가 발생했습니다.", ex);
        }
    }

    #endregion

    #region 어드민 유저 생성

    /// <summary>
    /// 어드민 단일 유저 생성 (이메일 인증 불필요)
    /// </summary>
    public async Task<bool> AdminCreateUserAsync(AdminCreateUserModel model)
    {
        try
        {
            var grade = await _db.Grades.Query()
                .FirstOrDefaultAsync(g => g.GradeCode == model.GradeCode)
                ?? await _db.Grades.Query().FirstOrDefaultAsync(g => g.GradeCode == "USER");

            var password = string.IsNullOrWhiteSpace(model.Password) ? "1234" : model.Password;

            var newUser = new User
            {
                LoginId = model.LoginId,
                PasswordHash = _hashProvider.ComputeHash(password),
                Name = model.Name,
                Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email,
                Mobile = PhoneNumber.Normalize(model.Mobile),   // 엑셀 일괄 등록의 하이픈 없는 번호도 형식 통일
                BirthDate = model.BirthDate,
                GradeId = grade?.GradeId ?? 1,
                EmailVerified = false,
                IsActive = true,
                InsertDate = DateTime.UtcNow,
                PasswordChangeDate = DateTime.UtcNow
            };

            await _db.Users.AddAsync(newUser);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("유저 생성 중 오류가 발생했습니다.", ex);
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            throw new InvalidOperationException("유저 생성 중 알 수 없는 오류가 발생했습니다.", ex);
        }
    }

    /// <summary>
    /// 어드민 일괄 유저 생성
    /// </summary>
    public async Task<(int success, int fail)> AdminBulkCreateUsersAsync(IEnumerable<AdminCreateUserModel> models)
    {
        int success = 0, fail = 0;

        foreach (var model in models)
        {
            try
            {
                await AdminCreateUserAsync(model);
                success++;
            }
            catch
            {
                fail++;
            }
        }

        return (success, fail);
    }

    #endregion

    #region 헬퍼

    /// <summary>
    /// 해당 사용자의 폐기되지 않은 로그인 세션을 모두 폐기 (저장은 호출한 쪽에서 함께 처리)
    /// </summary>
    /// <param name="userId"></param>
    /// <param name="reason">폐기 사유 (UserSession.RevokeReason)</param>
    /// <param name="exceptSessionId">유지할 세션 (현재 사용 중인 세션)</param>
    private async Task RevokeSessionsAsync(int userId, string reason, Guid? exceptSessionId = null)
    {
        var sessions = await _db.UserSessions.Query()
            .Where(s => s.UserId == userId && s.RevokedAt == null && s.SessionId != exceptSessionId)
            .ToListAsync();

        foreach (var session in sessions)
        {
            session.RevokedAt = DateTime.UtcNow;
            session.RevokeReason = reason;
            _db.UserSessions.Update(session);
        }
    }

    private static UserDto ToUserDto(User u) => new()
    {
        UserId        = u.UserId,
        LoginId       = u.LoginId ?? string.Empty,
        Name          = u.Name,
        Email         = u.Email ?? string.Empty,
        Mobile        = u.Mobile,
        GradeCode     = u.Grade?.GradeCode ?? "USER",
        GradeName     = u.Grade?.GradeName ?? "일반 유저",
        EmailVerified = u.EmailVerified,
        IsActive      = u.IsActive,
        LastLoginAt   = u.LastLoginAt,
        InsertDate    = u.InsertDate,
        BirthDate     = u.BirthDate
    };

    #endregion
}