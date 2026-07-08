using CryptoManager.Cryptography.Interfaces;
using Microsoft.EntityFrameworkCore;
using Resend;
using VisitHub.Infrastructure.Data.Entities;
using VisitHub.Infrastructure.Data.UnitOfWork;

namespace VisitHub.Domains.Email;

public class EmailService : IEmailService
{
    private readonly IResend _resend;
    private readonly IUnitOfWork _db;
    private readonly IHashProvider _hashProvider;
    
    public EmailService(IResend resend,  IUnitOfWork db, IHashProvider hashProvider)
    {
        _resend = resend;
        _db = db;
        _hashProvider = hashProvider;
    }

    /// <summary>
    /// 이메일 인증코드 전송 템플릿
    /// </summary>
    /// <param name="toEmail"></param>
    /// <param name="code"></param>
    public async Task SendVerificationCodeAsync(string toEmail, string code)
    {
        var message = new EmailMessage();
        message.From = "Acme <onboarding@resend.dev>";
        message.To.Add(toEmail);
        message.Subject = "이메일 인증 코드";
        message.HtmlBody = $"<p>인증 코드: <strong>{code}</strong></p>";

        await _resend.EmailSendAsync(message);
    }
    
    /// <summary>
    /// 이메일 인증 코드 생성
    /// </summary>
    /// <param name="userId"></param>
    /// <param name="purpose"></param>
    /// <param name="visitReserveId"></param>
    /// <exception cref="InvalidOperationException"></exception>
    public async Task<string> CreateVerificationCodeAsync(string email, EmailPurposeCode purpose, int? userId,int? visitReserveId)
    {
        try
        {
            if (userId is null && visitReserveId is null)
            {
                throw new InvalidOperationException("인증코드를 생성할 수 없습니다.");
            }

            string verifyCode = CreatVerifyCode();

            var emailVerify = new EmailVerification()
            {
                UserId = userId ?? null,
                Email =  email,
                PurposeCode = purpose.ToString(),
                TokenHash = _hashProvider.ComputeHash(verifyCode),
                ExpiresAt =  DateTime.Now.AddMinutes(5),
                VisitReserveId = visitReserveId ?? null,
            };
            
            await _db.Emails.AddAsync(emailVerify);
            await _db.SaveChangesAsync();
            return verifyCode;
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("인증코드 처리 중 오류가 발생했습니다.", ex);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("인증코드 중 알 수 없는 오류가 발생했습니다.", ex);
        }
    }

    /// <summary>
    /// 이메일 인증코드 확인
    /// </summary>
    /// <param name="email"></param>
    /// <param name="code"></param>
    /// <returns></returns>
    public async Task<bool> VerifycationCodeAsync(string email, string code)
    {
        var hashCode = await _db.Emails.Query()
            .Where(e => e.Email == email)
            .Select(e => e.TokenHash)
            .FirstOrDefaultAsync();

        if (!_hashProvider.VerifyHash(hashCode, code ?? string.Empty))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// 6자리 숫자 인증코드 생성
    /// </summary>
    /// <returns></returns>
    private string CreatVerifyCode()
    {
        string verifyCode = string.Empty;
        Random rnd = new Random();

        for (int i = 0; i < 6; i++)
        {
            verifyCode += rnd.Next(0, 9).ToString();
        }
        return verifyCode;
    }
}