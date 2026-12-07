using VisitHub.Models;

namespace VisitHub.Domains.Email;

public interface IEmailService
{
    /// <summary> 이메일 인증코드 생성 및 전송</summary>
    Task<ApiResponse> SendCodeAsync(string email, EmailPurposeCode purpose, int? userId = null, int? visitReserveId = null);
    
    /// <summary>이메일 인증코드 전송 템플릿</summary>
    Task<ApiResponse> SendVerificationCodeAsync(string toEmail, string code);

    /// <summary> 이메일 인증코드 생성</summary>
    Task<ApiResponse<string>> CreateVerificationCodeAsync(string email, EmailPurposeCode purpose, int? userId,int? visitReserveId);

    /// <summary> 이메일 인증코드 확인</summary>
    Task<bool> VerifycationCodeAsync(string email, string code, EmailPurposeCode purposeCode);

    /// <summary>발송 대기(QUEUED) 알림 메일 일괄 발송, 발송 시도 건수 반환 (EmailOutboxWorker에서 호출)</summary>
    Task<int> SendQueuedEmailsAsync(int batchSize, CancellationToken cancellationToken = default);
}