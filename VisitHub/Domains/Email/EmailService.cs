using System.Security.Cryptography;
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

    public async Task SendCodeAsync(string email, EmailPurposeCode purpose, int? userId = null, int? visitReserveId = null)
    {
        var code = await CreateVerificationCodeAsync(email, purpose, userId, visitReserveId);
        await SendVerificationCodeAsync(email, code);
    }

    /// <summary>
    /// 이메일 인증코드 전송 템플릿 (Outbox 테이블에 발신 기록 저장)
    /// </summary>
    /// <param name="toEmail"></param>
    /// <param name="code"></param>
    public async Task SendVerificationCodeAsync(string toEmail, string code)
    {
        var message = new EmailMessage();
        message.From = "Acme <onboarding@visithub.dev>";
        message.To.Add(toEmail);
        message.Subject = "이메일 인증 코드";
        message.HtmlBody = $"<p>인증 코드: <strong>{code}</strong></p>";

        var outbox = new EmailOutbox()
        {
            ToEmail = toEmail,
            TemplateCode = "VERIFICATION",
            Subject = message.Subject,
            StatusCode = "QUEUED",
            CreatedAt = DateTime.UtcNow,
        };

        try
        {
            var response = await _resend.EmailSendAsync(message);
            outbox.ResendMessageId = response.Content.ToString();
            outbox.StatusCode = "SENT";
            outbox.SentAt = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            outbox.StatusCode = "FAILED";
            outbox.ErrorMessage = ex.Message;
            throw;
        }
        finally
        {
            try
            {
                await _db.EmailOutboxes.AddAsync(outbox);
                await _db.SaveChangesAsync();
            }
            catch
            {
                // Outbox 기록 실패는 무시 (로깅만 하거나 그냥 넘김)
            }
        }
    }
    
    /// <summary>
    /// 이메일 인증 코드 생성
    /// </summary>
    /// <param name="email"></param>
    /// <param name="userId"></param>
    /// <param name="purpose"></param>
    /// <param name="visitReserveId"></param>
    /// <exception cref="InvalidOperationException"></exception>
    public async Task<string> CreateVerificationCodeAsync(string email, EmailPurposeCode purpose, int? userId,int? visitReserveId)
    {
        try
        {
            string verifyCode = CreatVerifyCode();

            var emailVerify = new EmailVerification()
            {
                UserId = userId ?? null,
                Email =  email,
                PurposeCode = purpose.ToString(),
                TokenHash = _hashProvider.ComputeHash(verifyCode),
                ExpiresAt =  DateTime.UtcNow.AddMinutes(5),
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
    /// <param name="purposeCode"></param>
    /// <returns></returns>
    public async Task<bool> VerifycationCodeAsync(string email, string code, EmailPurposeCode purposeCode)
    {
        var data = await _db.Emails.Query()
            .Where(e => e.Email == email && e.PurposeCode == purposeCode.ToString() 
                                         && e.UsedAt == null && e.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(e => e.ExpiresAt)
            .FirstOrDefaultAsync();

        if (data is null) return false;
        
        if (!_hashProvider.VerifyHash(code ?? string.Empty, data.TokenHash))
        {
            return false;
        }
        
        data.UsedAt = DateTime.UtcNow;
        _db.Emails.Update(data);
        await _db.SaveChangesAsync();
        
        return true;
    }

    /// <summary>
    /// 6자리 숫자 인증코드 생성
    /// </summary>
    /// <returns></returns>
    private string CreatVerifyCode()
    {
        var bytes = new byte[6];
        RandomNumberGenerator.Fill(bytes);
        string verifyCode = string.Concat(bytes.Select(b => (b % 10).ToString()));
        
        return verifyCode;
    }
}