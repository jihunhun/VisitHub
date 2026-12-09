using System.Security.Cryptography;
using System.Text.Json;
using CryptoManager.Cryptography.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Resend;
using VisitHub.Infrastructure.Data.Entities;
using VisitHub.Infrastructure.Data.UnitOfWork;
using VisitHub.Infrastructure.Helpers;
using VisitHub.Models;

namespace VisitHub.Domains.Email;

public class EmailService : IEmailService
{
    /// <summary>알림 메일 최대 발송 시도 횟수 (도달 시 FAILED)</summary>
    private const int MaxRetryCount = 3;

    private readonly IResend _resend;
    private readonly IUnitOfWork _db;
    private readonly IHashProvider _hashProvider;
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;

    /// <summary>발신자 (인증코드 메일과 알림 메일 공통, appsettings Email:FromAddress)</summary>
    private readonly string _fromAddress;

    public EmailService(IResend resend, IUnitOfWork db, IHashProvider hashProvider, IConfiguration configuration,
        ILogger<EmailService> logger, IOptions<EmailOptions> emailOptions)
    {
        _fromAddress = emailOptions.Value.FromAddress;
        _resend = resend;
        _db = db;
        _hashProvider = hashProvider;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// 인증코드 생성 후 발송 (생성 실패 시 발송하지 않음)
    /// </summary>
    public async Task<ApiResponse> SendCodeAsync(string email, EmailPurposeCode purpose, int? userId = null, int? visitReserveId = null)
    {
        var code = await CreateVerificationCodeAsync(email, purpose, userId, visitReserveId);
        if (!code.IsSuccess) return code;

        return await SendVerificationCodeAsync(email, code.Data!);
    }

    /// <summary>
    /// 이메일 인증코드 전송 템플릿 (Outbox 테이블에 발신 기록 저장)
    /// </summary>
    /// <param name="toEmail"></param>
    /// <param name="code"></param>
    public async Task<ApiResponse> SendVerificationCodeAsync(string toEmail, string code)
    {
        var message = new EmailMessage();
        message.From = _fromAddress;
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
            _logger.LogError(ex, "인증번호 메일 발송 실패");
            outbox.StatusCode = "FAILED";
            outbox.ErrorMessage = ex.Message;
        }

        try
        {
            await _db.EmailOutboxes.AddAsync(outbox);
            await _db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Outbox 기록 실패는 발송 결과에 영향을 주지 않는다 (로그만 남김)
            _logger.LogWarning(ex, "인증번호 메일 발송 기록 저장 실패");
        }

        return outbox.StatusCode == "SENT"
            ? ApiResponse.Success()
            : ApiResponse.Fail(ErrorCodes.EmailSendFailed, "인증번호 전송 중 오류가 발생했습니다.");
    }

    /// <summary>
    /// 발송 대기(QUEUED) 알림 메일 일괄 발송.
    /// 성공 시 SENT, 실패 시 RetryCount 증가 후 다음 주기에 재시도하며, 최대 횟수에 도달하면 FAILED 처리한다.
    /// 한 건의 실패가 다른 건에 영향을 주지 않도록 메일마다 따로 저장한다.
    /// </summary>
    /// <param name="batchSize"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<int> SendQueuedEmailsAsync(int batchSize, CancellationToken cancellationToken = default)
    {
        var queued = await _db.EmailOutboxes.Query()
            .Where(o => o.StatusCode == "QUEUED")
            .OrderBy(o => o.CreatedAt)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        var baseUrl = _configuration["App:BaseUrl"];

        foreach (var outbox in queued)
        {
            if (cancellationToken.IsCancellationRequested) break;

            try
            {
                if (!VisitNotificationTemplate.IsVisitTemplate(outbox.TemplateCode) || string.IsNullOrEmpty(outbox.PayloadJson))
                    throw new InvalidOperationException($"발송할 수 없는 메일입니다. (TemplateCode: {outbox.TemplateCode})");

                var payload = JsonSerializer.Deserialize<VisitNotificationPayload>(outbox.PayloadJson)
                              ?? throw new InvalidOperationException("메일 데이터를 읽을 수 없습니다.");

                var message = new EmailMessage();
                message.From = _fromAddress;
                message.To.Add(outbox.ToEmail);
                message.Subject = outbox.Subject;
                message.HtmlBody = VisitNotificationTemplate.RenderHtml(outbox.TemplateCode, payload, baseUrl);

                var response = await _resend.EmailSendAsync(message, cancellationToken);
                outbox.ResendMessageId = response.Content.ToString();
                outbox.StatusCode = "SENT";
                outbox.SentAt = DateTime.UtcNow;
                outbox.ErrorMessage = null;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                outbox.RetryCount++;
                outbox.ErrorMessage = ex.Message.Length > 500 ? ex.Message[..500] : ex.Message;
                if (outbox.RetryCount >= MaxRetryCount)
                    outbox.StatusCode = "FAILED";
            }

            _db.EmailOutboxes.Update(outbox);
            await _db.SaveChangesAsync(cancellationToken);
        }

        return queued.Count;
    }
    
    /// <summary>
    /// 이메일 인증 코드 생성
    /// </summary>
    /// <param name="email"></param>
    /// <param name="userId"></param>
    /// <param name="purpose"></param>
    /// <param name="visitReserveId"></param>
    public async Task<ApiResponse<string>> CreateVerificationCodeAsync(string email, EmailPurposeCode purpose, int? userId,int? visitReserveId)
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
            return ApiResponse<string>.Success(verifyCode);
        }
        catch (Exception ex)
        {
            return ServiceFailure.FromException<string>(_logger, ex, "인증코드 처리");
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